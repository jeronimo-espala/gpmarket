using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barraca> Barracas => Set<Barraca>();
    public DbSet<GuardaSol> GuardaSois => Set<GuardaSol>();
    public DbSet<CadeiraPraia> CadeirasPraia => Set<CadeiraPraia>();
    public DbSet<BarracaPreco> BarracaPrecos => Set<BarracaPreco>();
    public DbSet<Aluguel> Alugueis => Set<Aluguel>();
    public DbSet<AluguelItem> AluguelItens => Set<AluguelItem>();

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
            e.Property(b => b.Ativa).HasColumnName("ativa").HasDefaultValue(true);
            e.Property(b => b.CriadoEm).HasColumnName("criado_em");
            e.Property(b => b.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(b => new { b.Cidade, b.Praia });
        });

        modelBuilder.Entity<GuardaSol>(e =>
        {
            e.ToTable("guarda_sois");
            e.HasKey(g => g.Id);
            e.Property(g => g.Id).HasColumnName("id");
            e.Property(g => g.BarracaId).HasColumnName("barraca_id");
            e.Property(g => g.Codigo).HasColumnName("codigo").HasMaxLength(20).IsRequired();
            e.Property(g => g.Descricao).HasColumnName("descricao").HasMaxLength(200);
            e.Property(g => g.Ativo).HasColumnName("ativo").HasDefaultValue(true);
            e.Property(g => g.CriadoEm).HasColumnName("criado_em");
            e.Property(g => g.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(g => new { g.BarracaId, g.Codigo }).IsUnique();
            e.HasOne(g => g.Barraca)
                .WithMany(b => b.GuardaSois)
                .HasForeignKey(g => g.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<CadeiraPraia>(e =>
        {
            e.ToTable("cadeiras_praia");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("id");
            e.Property(c => c.BarracaId).HasColumnName("barraca_id");
            e.Property(c => c.Codigo).HasColumnName("codigo").HasMaxLength(20).IsRequired();
            e.Property(c => c.Descricao).HasColumnName("descricao").HasMaxLength(200);
            e.Property(c => c.Ativa).HasColumnName("ativa").HasDefaultValue(true);
            e.Property(c => c.CriadoEm).HasColumnName("criado_em");
            e.Property(c => c.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(c => new { c.BarracaId, c.Codigo }).IsUnique();
            e.HasOne(c => c.Barraca)
                .WithMany(b => b.CadeirasPraia)
                .HasForeignKey(c => c.BarracaId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BarracaPreco>(e =>
        {
            e.ToTable("barraca_precos");
            e.HasKey(p => p.Id);
            e.Property(p => p.Id).HasColumnName("id");
            e.Property(p => p.BarracaId).HasColumnName("barraca_id");
            e.Property(p => p.TipoItem).HasColumnName("tipo_item").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<TipoItem>(EnumTextos.TipoItem));
            e.Property(p => p.Modalidade).HasColumnName("modalidade").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<ModalidadeCobranca>(EnumTextos.Modalidade));
            e.Property(p => p.DuracaoHoras).HasColumnName("duracao_horas");
            e.Property(p => p.Valor).HasColumnName("valor").HasPrecision(10, 2);
            e.Property(p => p.Ativo).HasColumnName("ativo").HasDefaultValue(true);
            e.Property(p => p.CriadoEm).HasColumnName("criado_em");
            e.Property(p => p.AtualizadoEm).HasColumnName("atualizado_em");
            e.HasIndex(p => new { p.BarracaId, p.TipoItem, p.Modalidade, p.DuracaoHoras })
                .IsUnique()
                .AreNullsDistinct(false);
            e.HasOne(p => p.Barraca)
                .WithMany(b => b.Precos)
                .HasForeignKey(p => p.BarracaId)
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
            e.Property(i => i.GuardaSolId).HasColumnName("guarda_sol_id");
            e.Property(i => i.CadeiraPraiaId).HasColumnName("cadeira_praia_id");
            e.Property(i => i.Modalidade).HasColumnName("modalidade").HasMaxLength(20)
                .HasConversion(new EnumTextoConverter<ModalidadeCobranca>(EnumTextos.Modalidade));
            e.Property(i => i.DuracaoHoras).HasColumnName("duracao_horas");
            e.Property(i => i.Valor).HasColumnName("valor").HasPrecision(10, 2);
            e.HasIndex(i => new { i.AluguelId, i.GuardaSolId }).IsUnique();
            e.HasIndex(i => new { i.AluguelId, i.CadeiraPraiaId }).IsUnique();
            e.HasOne(i => i.Aluguel)
                .WithMany(a => a.Itens)
                .HasForeignKey(i => i.AluguelId)
                .OnDelete(DeleteBehavior.Cascade);
            // Item com histórico de aluguel não pode ser excluído (só desativado).
            e.HasOne(i => i.GuardaSol)
                .WithMany()
                .HasForeignKey(i => i.GuardaSolId)
                .OnDelete(DeleteBehavior.NoAction);
            e.HasOne(i => i.CadeiraPraia)
                .WithMany()
                .HasForeignKey(i => i.CadeiraPraiaId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
