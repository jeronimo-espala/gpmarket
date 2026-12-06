using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IBarracaRepository
{
    Task<List<Barraca>> ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas);
    Task<Barraca?> ObterPorIdAsync(Guid id);
    Task AtualizarAsync(Barraca barraca);
}
