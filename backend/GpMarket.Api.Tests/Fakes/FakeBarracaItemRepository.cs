using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Em memória: itens e reposições de estoque (preços não são usados nos testes de reposição).</summary>
public class FakeBarracaItemRepository : IBarracaItemRepository
{
    public List<BarracaItem> Itens { get; } = [];
    public List<BarracaItemReposicao> Reposicoes { get; } = [];

    public Task<bool> BarracaExisteAsync(Guid barracaId) => Task.FromResult(true);

    public Task<List<BarracaItem>> ListarAsync(Guid barracaId, bool apenasAtivos) =>
        Task.FromResult(Itens.Where(i => i.BarracaId == barracaId && (!apenasAtivos || i.Ativo)).ToList());

    public Task<BarracaItem?> ObterPorIdAsync(Guid id) => Task.FromResult(Itens.FirstOrDefault(i => i.Id == id));

    public Task<bool> NomeEmUsoAsync(Guid barracaId, string nome, Guid? ignorarItemId) =>
        Task.FromResult(Itens.Any(i => i.BarracaId == barracaId && i.Id != ignorarItemId
            && string.Equals(i.Nome, nome, StringComparison.OrdinalIgnoreCase)));

    public Task<bool> TemAlugueisAsync(Guid itemId) => Task.FromResult(false);

    public Task AdicionarItemAsync(BarracaItem item)
    {
        Itens.Add(item);
        return Task.CompletedTask;
    }

    public Task RemoverItemAsync(BarracaItem item)
    {
        Itens.Remove(item);
        return Task.CompletedTask;
    }

    public Task<BarracaPreco?> ObterPrecoPorIdAsync(Guid id) => Task.FromResult<BarracaPreco?>(null);

    public Task<bool> OpcaoPrecoEmUsoAsync(Guid itemId, ModalidadeCobranca modalidade, int? duracaoHoras, Guid? ignorarPrecoId) =>
        Task.FromResult(false);

    public Task AdicionarPrecoAsync(BarracaPreco preco) => Task.CompletedTask;
    public Task RemoverPrecoAsync(BarracaPreco preco) => Task.CompletedTask;

    public Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) =>
        Task.FromResult(Reposicoes
            .Where(r => r.CriadoEm >= desdeUtc && Itens.Any(i => i.Id == r.BarracaItemId && i.BarracaId == barracaId))
            .GroupBy(r => r.BarracaItemId)
            .ToDictionary(g => g.Key, g => g.Sum(r => r.Quantidade)));

    public Task AdicionarReposicaoAsync(BarracaItemReposicao reposicao)
    {
        Reposicoes.Add(reposicao);
        return Task.CompletedTask;
    }

    public Task SalvarAsync() => Task.CompletedTask;
}
