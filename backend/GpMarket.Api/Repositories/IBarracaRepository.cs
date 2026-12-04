using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IBarracaRepository
{
    Task<List<Barraca>> ListarAsync(string? busca, bool apenasAtivas);
    Task<Barraca?> ObterPorIdAsync(Guid id);
    Task AdicionarAsync(Barraca barraca);
    Task AtualizarAsync(Barraca barraca);
    Task RemoverAsync(Barraca barraca);
}
