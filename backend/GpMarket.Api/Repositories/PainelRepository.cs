using GpMarket.Api.Data;
using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

public class PainelRepository(AppDbContext db) : IPainelRepository
{
    public Task<List<Barraca>> BarracasDoDonoAsync(Guid donoId) =>
        db.Barracas.AsNoTracking().Where(b => b.DonoId == donoId).OrderBy(b => b.Nome).ToListAsync();

    public Task<List<Aluguel>> AtivosAsync(Guid barracaId) =>
        ComDetalhes().Where(a => a.BarracaId == barracaId && a.Status == StatusAluguel.Ativo).ToListAsync();

    public Task<List<Aluguel>> EncerradosEntreAsync(Guid barracaId, DateTime deUtc, DateTime ateUtcExclusivo) =>
        ComDetalhes()
            .Where(a => a.BarracaId == barracaId && a.Status != StatusAluguel.Ativo
                && a.FinalizadoEm >= deUtc && a.FinalizadoEm < ateUtcExclusivo)
            .ToListAsync();

    public Task<List<BarracaItem>> ItensAtivosAsync(Guid barracaId) =>
        db.BarracaItens.AsNoTracking().Where(i => i.BarracaId == barracaId && i.Ativo).ToListAsync();

    private IQueryable<Aluguel> ComDetalhes() =>
        db.Alugueis.AsNoTracking()
            .Include(a => a.Itens).ThenInclude(i => i.BarracaItem)
            .Include(a => a.CriadoPor)
            .Include(a => a.EncerradoPor)
            .AsSplitQuery();

    public Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) =>
        db.ReposicoesDesdeAsync(barracaId, desdeUtc);
}
