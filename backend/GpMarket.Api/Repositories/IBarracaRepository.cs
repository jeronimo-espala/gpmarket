using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IBarracaRepository
{
    Task<List<Barraca>> ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas);
    Task<Barraca?> ObterPorIdAsync(Guid id);
    Task AtualizarAsync(Barraca barraca);

    // Admin: enxerga todas as barracas, com dono e ajudantes.
    Task<List<Barraca>> ListarTodasAsync(string? busca);
    /// <summary>Rastreada, com Dono e Ajudantes (e o Usuario de cada um); depois de alterar, chamar <see cref="SalvarAsync"/>.</summary>
    Task<Barraca?> ObterCompletaAsync(Guid id);
    Task AdicionarAsync(Barraca barraca);
    Task RemoverAsync(Barraca barraca);
    Task SalvarAsync();
    Task<bool> TemComoDonoAsync(Guid usuarioId);
    /// <summary>Dono ou ajudante de alguma barraca.</summary>
    Task<bool> EstaVinculadoAsync(Guid usuarioId);
}
