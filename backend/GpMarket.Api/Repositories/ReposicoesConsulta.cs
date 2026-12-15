using GpMarket.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

/// <summary>Consulta usada pelos repositórios de item, aluguel e painel.</summary>
public static class ReposicoesConsulta
{
    /// <summary>Soma das reposições de cada item da barraca lançadas a partir de <paramref name="desdeUtc"/>.</summary>
    public static Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(this AppDbContext db, Guid barracaId, DateTime desdeUtc) =>
        db.BarracaItemReposicoes.AsNoTracking()
            .Where(r => r.BarracaItem!.BarracaId == barracaId && r.CriadoEm >= desdeUtc)
            .GroupBy(r => r.BarracaItemId)
            .Select(g => new { ItemId = g.Key, Quantidade = g.Sum(r => r.Quantidade) })
            .ToDictionaryAsync(x => x.ItemId, x => x.Quantidade);
}
