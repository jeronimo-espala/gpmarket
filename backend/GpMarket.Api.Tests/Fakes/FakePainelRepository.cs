using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Em memória; guarda o último intervalo pedido em EncerradosEntreAsync.</summary>
public class FakePainelRepository : IPainelRepository
{
    public List<Barraca> Barracas { get; } = [];
    public List<Aluguel> Alugueis { get; } = [];
    public List<BarracaItem> Itens { get; } = [];
    public (DateTime De, DateTime Ate)? UltimoIntervalo { get; private set; }

    public Task<List<Barraca>> BarracasDoDonoAsync(Guid donoId) =>
        Task.FromResult(Barracas.Where(b => b.DonoId == donoId).OrderBy(b => b.Nome).ToList());

    public Task<List<Aluguel>> AtivosAsync(Guid barracaId) =>
        Task.FromResult(Alugueis.Where(a => a.BarracaId == barracaId && a.Status == StatusAluguel.Ativo).ToList());

    public Task<List<Aluguel>> EncerradosEntreAsync(Guid barracaId, DateTime deUtc, DateTime ateUtcExclusivo)
    {
        UltimoIntervalo = (deUtc, ateUtcExclusivo);
        return Task.FromResult(Alugueis.Where(a => a.BarracaId == barracaId && a.Status != StatusAluguel.Ativo
            && a.FinalizadoEm >= deUtc && a.FinalizadoEm < ateUtcExclusivo).ToList());
    }

    public Dictionary<Guid, int> Reposicoes { get; } = [];
    public DateTime? UltimoDesdeReposicoes { get; private set; }

    public Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc)
    {
        UltimoDesdeReposicoes = desdeUtc;
        return Task.FromResult(new Dictionary<Guid, int>(Reposicoes));
    }

    public Task<List<BarracaItem>> ItensAtivosAsync(Guid barracaId) =>
        Task.FromResult(Itens.Where(i => i.BarracaId == barracaId && i.Ativo).ToList());
}
