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
}
