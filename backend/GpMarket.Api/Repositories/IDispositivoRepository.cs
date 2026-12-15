using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IDispositivoRepository
{
    Task<bool> BarracaExisteAsync(Guid barracaId);

    /// <summary>Rastreado: alterar e chamar <see cref="AtualizarAsync"/>.</summary>
    Task<BarracaDispositivo?> ObterAsync(string token, Guid barracaId);

    Task<List<string>> ListarTokensAsync(Guid barracaId);
    Task AdicionarAsync(BarracaDispositivo dispositivo);
    Task AtualizarAsync(BarracaDispositivo dispositivo);
    Task RemoverPorTokensAsync(IEnumerable<string> tokens);

    /// <summary>Apaga os celulares registrados pelo usuário (em todas as barracas, ou só em uma).</summary>
    Task RemoverDoUsuarioAsync(Guid usuarioId, Guid? barracaId = null);
}
