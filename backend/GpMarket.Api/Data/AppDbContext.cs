using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barraca> Barracas => Set<Barraca>();
    public DbSet<BarracaItem> BarracaItens => Set<BarracaItem>();
    public DbSet<BarracaPreco> BarracaPrecos => Set<BarracaPreco>();
    public DbSet<BarracaItemReposicao> BarracaItemReposicoes => Set<BarracaItemReposicao>();
    public DbSet<Aluguel> Alugueis => Set<Aluguel>();
    public DbSet<AluguelItem> AluguelItens => Set<AluguelItem>();
    public DbSet<BarracaDispositivo> BarracaDispositivos => Set<BarracaDispositivo>();
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Sessao> Sessoes => Set<Sessao>();
    public DbSet<BarracaAjudante> BarracaAjudantes => Set<BarracaAjudante>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Barraca>(e =>
        {
            e.ToTable("barracas");
            e.HasKey(b => b.Id);
            e.Property(b => b.Id).HasColumnName("id");
            e.Property(b => b.Nome).HasColumnName("nome").HasMaxLength(120).IsRequired();
            e.Property(b => b.Descricao).HasColumnName("descricao").HasMaxLength(500);
            e.Property(b => b.Telefone).HasColumnName("telefone").HasMaxLength(20);
            e.Property(b => b.Praia).HasColumnName("praia").HasMaxLength(120).IsRequired();
            e.Property(b => b.Cidade).HasColumnName("cidade").HasMaxLength(120).IsRequired();
            e.Property(b => b.Estado).HasColumnName("estado").HasMaxLength(2).IsFixedLength().IsRequired();
            e.Property(b => b.Latitude).HasColumnName("latitude");
            e.Property(b => b.Longitude).HasColumnName("longitude");
            e.Property(b => b.PixTipoChave).HasColumnName("pix_tipo_chave").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<TipoChavePix>(EnumTextos.TipoChavePix));
            e.Property(b => b.PixChave).HasColumnName("pix_chave").HasMaxLength(77);
            e.Property(b => b.Ativa).HasColumnName("ativa").HasDefaultValue(true);
            e.Property(b => b.Modo).HasColumnName("modo").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<ModoPraia>(EnumTextos.ModoPraia)).HasDefaultValue(ModoPraia.Lotada);
            e.Property(b => b.CriadoEm).HasColumnName("criado_em");
            e.Property(b => b.AtualizadoEm).HasColumnName("atualizado_em");
            e.Property(b => b.DonoId).HasColumnName("dono_id");
            e.HasIndex(b => new { b.Cidade, b.Praia });
            e.HasIndex(b => b.DonoId);
            // Usuário não é apagado: sem cascade.
            e.HasOne(b => b.Dono)
                .WithMany()
                .HasForeignKey(b => b.DonoId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<BarracaItem>(e =>
        {
            e.ToTable("barraca_itens");
            e.HasKey(i => i.Id);
            e.Property(i => i.Id).HasColumnName("id");
            e.Property(i => i.BarracaId).HasColumnName("barraca_id");
            e.Property(i => i.Nome).HasColumnName("nome").HasMaxLength(60).IsRequired();
            e.Property(i => i.QuantidadeTotal).HasColumnName("quantidade_total");
            e.Property(i => i.Ativo).HasColumnName("ativo").HasDefaultValue(true);
            e.Property(i => i.CriadoEm).HasColumnName("criado_em");
            e.Property(i => i.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(i => new { i.BarracaId, i.Nome }).IsUnique();
            e.HasOne(i => i.Barraca)
                .WithMany(b => b.Itens)
                .HasForeignKey(i => i.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BarracaPreco>(e =>
        {
            e.ToTable("barraca_precos");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("id");
            e.Property(p => p.BarracaItemId).HasColumnName("barraca_item_id");
            e.Property(p => p.Modalidade).HasColumnName("modalidade").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<ModalidadeCobranca>(EnumTextos.Modalidade));
            e.Property(p => p.DuracaoHoras).HasColumnName("duracao_horas");
            e.Property(p => p.Valor).HasColumnName("valor").HasPrecision(10, 2);
            e.Property(p => p.Ativo).HasColumnName("ativo").HasDefaultValue(true);
            e.Property(p => p.CriadoEm).HasColumnName("criado_em");
            e.Property(p => p.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(p => new { p.BarracaItemId, p.Modalidade, p.DuracaoHoras })
                .IsUnique()
                .AreNullsDistinct(false);
            e.HasOne(p => p.BarracaItem)
                .WithMany(i => i.Precos)
                .HasForeignKey(p => p.BarracaItemId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BarracaItemReposicao>(e =>
        {
            e.ToTable("barraca_item_reposicoes");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasColumnName("id");
            e.Property(r => r.BarracaItemId).HasColumnName("barraca_item_id");
            e.Property(r => r.Quantidade).HasColumnName("quantidade");
            e.Property(r => r.CriadoPorId).HasColumnName("criado_por_id");
            e.Property(r => r.CriadoEm).HasColumnName("criado_em");
            e.HasIndex(r => new { r.BarracaItemId, r.CriadoEm });
            e.HasOne(r => r.BarracaItem)
                .WithMany()
                .HasForeignKey(r => r.BarracaItemId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(r => r.CriadoPorId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Aluguel>(e =>
        {
            e.ToTable("alugueis");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.BarracaId).HasColumnName("barraca_id");
            e.Property(a => a.CodigoAcesso).HasColumnName("codigo_acesso").HasMaxLength(16).IsRequired();
            e.Property(a => a.ClienteNome).HasColumnName("cliente_nome").HasMaxLength(120);
            e.Property(a => a.ClienteTelefone).HasColumnName("cliente_telefone").HasMaxLength(20);
            e.Property(a => a.NumeroDoDia).HasColumnName("numero_do_dia");
            e.Property(a => a.Latitude).HasColumnName("latitude");
            e.Property(a => a.Longitude).HasColumnName("longitude");
            e.Property(a => a.PrecisaoMetros).HasColumnName("precisao_metros");
            e.Property(a => a.LocalizacaoOrigem).HasColumnName("localizacao_origem").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<OrigemLocalizacao>(EnumTextos.OrigemLocalizacao));
            e.Property(a => a.LocalizacaoEm).HasColumnName("localizacao_em");
            e.Property(a => a.Modo).HasColumnName("modo").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<ModoPraia>(EnumTextos.ModoPraia)).HasDefaultValue(ModoPraia.Lotada);
            e.Property(a => a.Status).HasColumnName("status").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<StatusAluguel>(EnumTextos.StatusAluguel));
            e.Property(a => a.IniciadoEm).HasColumnName("iniciado_em");
            e.Property(a => a.FinalizadoEm).HasColumnName("finalizado_em");
            e.Property(a => a.EncerramentoSolicitadoEm).HasColumnName("encerramento_solicitado_em");
            e.Property(a => a.ValorTotal).HasColumnName("valor_total").HasPrecision(10, 2);
            e.Property(a => a.FormaPagamento).HasColumnName("forma_pagamento").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<FormaPagamento>(EnumTextos.FormaPagamento));
            e.Property(a => a.PagarNoFim).HasColumnName("pagar_no_fim");
            e.Property(a => a.PagoEm).HasColumnName("pago_em");
            e.Property(a => a.CriadoEm).HasColumnName("criado_em");
            e.Property(a => a.AtualizadoEm).HasColumnName("atualizado_em");
            e.Property(a => a.CriadoPorId).HasColumnName("criado_por_id");
            e.Property(a => a.EncerradoPorId).HasColumnName("encerrado_por_id");
            e.HasIndex(a => a.CodigoAcesso).IsUnique();
            e.HasIndex(a => new { a.BarracaId, a.Status });
            e.HasIndex(a => new { a.BarracaId, a.FinalizadoEm });
            e.HasOne(a => a.CriadoPor).WithMany().HasForeignKey(a => a.CriadoPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.EncerradoPor).WithMany().HasForeignKey(a => a.EncerradoPorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Barraca)
                .WithMany(b => b.Alugueis)
                .HasForeignKey(a => a.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AluguelItem>(e =>
        {
            e.ToTable("aluguel_itens");
            e.HasKey(i => i.Id);
            e.Property(i => i.Id).HasColumnName("id");
            e.Property(i => i.AluguelId).HasColumnName("aluguel_id");
            e.Property(i => i.BarracaItemId).HasColumnName("barraca_item_id");
            e.Property(i => i.Quantidade).HasColumnName("quantidade");
            e.Property(i => i.Modalidade).HasColumnName("modalidade").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<ModalidadeCobranca>(EnumTextos.Modalidade));
            e.Property(i => i.DuracaoHoras).HasColumnName("duracao_horas");
            e.Property(i => i.ValorTabela).HasColumnName("valor_tabela").HasPrecision(10, 2);
            e.Property(i => i.ValorUnitario).HasColumnName("valor_unitario").HasPrecision(10, 2);
            e.HasIndex(i => i.AluguelId);
            e.HasIndex(i => i.BarracaItemId);
            e.HasOne(i => i.Aluguel)
                .WithMany(a => a.Itens)
                .HasForeignKey(i => i.AluguelId)
                .OnDelete(DeleteBehavior.Cascade);
            // Item com histórico de aluguel não pode ser excluído (só desativado).
            e.HasOne(i => i.BarracaItem)
                .WithMany()
                .HasForeignKey(i => i.BarracaItemId)
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<BarracaDispositivo>(e =>
        {
            e.ToTable("barraca_dispositivos");
            e.HasKey(d => d.Id);
            e.Property(d => d.Id).HasColumnName("id");
            e.Property(d => d.BarracaId).HasColumnName("barraca_id");
            e.Property(d => d.TokenPush).HasColumnName("token_push").HasMaxLength(255).IsRequired();
            e.Property(d => d.Plataforma).HasColumnName("plataforma").HasMaxLength(10)
                .HasConversion(new EnumTextoConverter<PlataformaDispositivo>(EnumTextos.Plataforma));
            e.Property(d => d.CriadoEm).HasColumnName("criado_em");
            e.Property(d => d.AtualizadoEm).HasColumnName("atualizado_em");
            e.Property(d => d.UsuarioId).HasColumnName("usuario_id");
            e.HasIndex(d => new { d.TokenPush, d.BarracaId }).IsUnique();
            e.HasIndex(d => d.BarracaId);
            e.HasIndex(d => d.UsuarioId);
            e.HasOne<Usuario>()
                .WithMany()
                .HasForeignKey(d => d.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(d => d.Barraca)
                .WithMany()
                .HasForeignKey(d => d.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Usuario>(e =>
        {
            e.ToTable("usuarios");
            e.HasKey(u => u.Id);
            e.Property(u => u.Id).HasColumnName("id");
            e.Property(u => u.Nome).HasColumnName("nome").HasMaxLength(120).IsRequired();
            e.Property(u => u.Login).HasColumnName("usuario").HasMaxLength(60).IsRequired();
            e.Property(u => u.SenhaHash).HasColumnName("senha_hash").HasMaxLength(255).IsRequired();
            e.Property(u => u.Papel).HasColumnName("papel").HasMaxLength(10)
                .HasConversion(new EnumTextoConverter<PapelUsuario>(EnumTextos.PapelUsuario));
            e.Property(u => u.Cpf).HasColumnName("cpf").HasMaxLength(11).IsFixedLength();
            e.Property(u => u.Telefone).HasColumnName("telefone").HasMaxLength(20);
            e.Property(u => u.Email).HasColumnName("email").HasMaxLength(254);
            e.Property(u => u.Ativo).HasColumnName("ativo");
            e.Property(u => u.CriadoEm).HasColumnName("criado_em");
            e.Property(u => u.AtualizadoEm).HasColumnName("atualizado_em");
        });

        modelBuilder.Entity<Sessao>(e =>
        {
            e.ToTable("sessoes");
            e.HasKey(s => s.Id);
            e.Property(s => s.Id).HasColumnName("id");
            e.Property(s => s.UsuarioId).HasColumnName("usuario_id");
            e.Property(s => s.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsFixedLength().IsRequired();
            e.Property(s => s.CriadoEm).HasColumnName("criado_em");
            e.Property(s => s.ExpiraEm).HasColumnName("expira_em");
            e.Property(s => s.UltimoUsoEm).HasColumnName("ultimo_uso_em");
            e.HasIndex(s => s.TokenHash).IsUnique();
            e.HasIndex(s => s.UsuarioId);
            e.HasOne(s => s.Usuario)
                .WithMany()
                .HasForeignKey(s => s.UsuarioId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BarracaAjudante>(e =>
        {
            e.ToTable("barraca_ajudantes");
            e.HasKey(a => new { a.BarracaId, a.UsuarioId });
            e.Property(a => a.BarracaId).HasColumnName("barraca_id");
            e.Property(a => a.UsuarioId).HasColumnName("usuario_id");
            e.Property(a => a.CriadoEm).HasColumnName("criado_em");
            e.HasIndex(a => a.UsuarioId);
            e.HasOne<Barraca>()
                .WithMany(b => b.Ajudantes)
                .HasForeignKey(a => a.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Usuario)
                .WithMany()
                .HasForeignKey(a => a.UsuarioId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
