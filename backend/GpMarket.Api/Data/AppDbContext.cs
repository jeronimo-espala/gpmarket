using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Barraca> Barracas => Set<Barraca>();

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
    }
}
