using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Repositório de barracas em memória.</summary>
public class FakeBarracaRepository : IBarracaRepository
{
    public List<Barraca> Barracas { get; } = [];

    public Task<List<Barraca>> ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas) =>
        Task.FromResult(Barracas
            .Where(b => b.DonoId == usuarioId || b.Ajudantes.Any(a => a.UsuarioId == usuarioId))
            .Where(b => !apenasAtivas || b.Ativa)
            .OrderBy(b => b.Nome)
            .ToList());

    public Task<Barraca?> ObterPorIdAsync(Guid id) =>
        Task.FromResult(Barracas.FirstOrDefault(b => b.Id == id));

    public Task AtualizarAsync(Barraca barraca) => Task.CompletedTask;

    public Task<List<Barraca>> ListarTodasAsync(string? busca) =>
        Task.FromResult(Barracas
            .Where(b => string.IsNullOrWhiteSpace(busca) ||
                        b.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase) ||
                        b.Praia.Contains(busca, StringComparison.OrdinalIgnoreCase) ||
                        b.Cidade.Contains(busca, StringComparison.OrdinalIgnoreCase))
            .OrderBy(b => b.Nome)
            .ToList());

    public Task<Barraca?> ObterCompletaAsync(Guid id) => ObterPorIdAsync(id);

    public Task AdicionarAsync(Barraca barraca)
    {
        Barracas.Add(barraca);
        return Task.CompletedTask;
    }

    public Task RemoverAsync(Barraca barraca)
    {
        Barracas.Remove(barraca);
        return Task.CompletedTask;
    }

    public Task SalvarAsync() => Task.CompletedTask;

    public Task<bool> TemComoDonoAsync(Guid usuarioId) =>
        Task.FromResult(Barracas.Any(b => b.DonoId == usuarioId));

    public Task<bool> EstaVinculadoAsync(Guid usuarioId) =>
        Task.FromResult(Barracas.Any(b => b.DonoId == usuarioId || b.Ajudantes.Any(a => a.UsuarioId == usuarioId)));
}
