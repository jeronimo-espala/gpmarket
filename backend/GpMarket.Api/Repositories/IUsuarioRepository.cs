using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IUsuarioRepository
{
    /// <summary>Busca sem diferenciar maiúsculas; o chamador já entrega o login aparado.</summary>
    Task<Usuario?> ObterPorLoginAsync(string login);
    Task<Usuario?> ObterPorIdAsync(Guid id);
    /// <summary>CPF já normalizado (11 dígitos).</summary>
    Task<Usuario?> ObterPorCpfAsync(string cpf);
    Task<List<Usuario>> ListarAsync(PapelUsuario? papel, string? busca);
    Task AdicionarAsync(Usuario usuario);
    /// <summary>Sessão com o Usuario carregado, ou null.</summary>
    Task<Sessao?> ObterSessaoPorHashAsync(string tokenHash);
    Task AdicionarSessaoAsync(Sessao s);
    Task RemoverSessaoAsync(string tokenHash);
    Task RemoverSessoesAsync(Guid usuarioId, string? excetoTokenHash = null);
    Task SalvarAsync();
}
