using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IDispositivoRepository
{
    Task<bool> BarracaExisteAsync(Guid barracaId);

    /// <summary>Rastreado: alterar e chamar <see cref="AtualizarAsync"/>.</summary>
    Task<BarracaDispositivo?> ObterPorTokenAsync(string token);

    Task<List<string>> ListarTokensAsync(Guid barracaId);
    Task AdicionarAsync(BarracaDispositivo dispositivo);
    Task AtualizarAsync(BarracaDispositivo dispositivo);
    Task RemoverPorTokensAsync(IEnumerable<string> tokens);
}
