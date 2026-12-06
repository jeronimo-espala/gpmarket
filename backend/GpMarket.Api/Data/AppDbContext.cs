using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barraca> Barracas => Set<Barraca>();
    public DbSet<BarracaItem> BarracaItens => Set<BarracaItem>();
    public DbSet<BarracaPreco> BarracaPrecos => Set<BarracaPreco>();
    public DbSet<Aluguel> Alugueis => Set<Aluguel>();
    public DbSet<AluguelItem> AluguelItens => Set<AluguelItem>();
    public DbSet<BarracaDispositivo> BarracaDispositivos => Set<BarracaDispositivo>();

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
            e.Property(b => b.CriadoEm).HasColumnName("criado_em");
            e.Property(b => b.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(b => new { b.Cidade, b.Praia });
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

        modelBuilder.Entity<Aluguel>(e =>
        {
            e.ToTable("alugueis");
            e.HasKey(a => a.Id);
            e.Property(a => a.Id).HasColumnName("id");
            e.Property(a => a.BarracaId).HasColumnName("barraca_id");
            e.Property(a => a.CodigoAcesso).HasColumnName("codigo_acesso").HasMaxLength(16).IsRequired();
            e.Property(a => a.ClienteNome).HasColumnName("cliente_nome").HasMaxLength(120);
            e.Property(a => a.ClienteTelefone).HasColumnName("cliente_telefone").HasMaxLength(20);
            e.Property(a => a.Latitude).HasColumnName("latitude");
            e.Property(a => a.Longitude).HasColumnName("longitude");
            e.Property(a => a.PrecisaoMetros).HasColumnName("precisao_metros");
            e.Property(a => a.LocalizacaoOrigem).HasColumnName("localizacao_origem").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<OrigemLocalizacao>(EnumTextos.OrigemLocalizacao));
            e.Property(a => a.LocalizacaoEm).HasColumnName("localizacao_em");
            e.Property(a => a.Status).HasColumnName("status").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<StatusAluguel>(EnumTextos.StatusAluguel));
            e.Property(a => a.IniciadoEm).HasColumnName("iniciado_em");
            e.Property(a => a.FinalizadoEm).HasColumnName("finalizado_em");
            e.Property(a => a.EncerramentoSolicitadoEm).HasColumnName("encerramento_solicitado_em");
            e.Property(a => a.ValorTotal).HasColumnName("valor_total").HasPrecision(10, 2);
            e.Property(a => a.CriadoEm).HasColumnName("criado_em");
            e.Property(a => a.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(a => a.CodigoAcesso).IsUnique();
            e.HasIndex(a => new { a.BarracaId, a.Status });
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
            e.HasIndex(d => d.TokenPush).IsUnique();
            e.HasIndex(d => d.BarracaId);
            e.HasOne(d => d.Barraca)
                .WithMany()
                .HasForeignKey(d => d.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
