using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IUsuarioRepository
{
    /// <summary>Busca sem diferenciar maiúsculas; o chamador já entrega o login aparado.</summary>
    Task<Usuario?> ObterPorLoginAsync(string login);
    Task<Usuario?> ObterPorIdAsync(Guid id);
    /// <summary>Sessão com o Usuario carregado, ou null.</summary>
    Task<Sessao?> ObterSessaoPorHashAsync(string tokenHash);
    Task AdicionarSessaoAsync(Sessao s);
    Task RemoverSessaoAsync(string tokenHash);
    Task RemoverSessoesAsync(Guid usuarioId, string? excetoTokenHash = null);
    Task SalvarAsync();
}
