using GpMarket.Api.Dtos;
using GpMarket.Api.Models;

namespace GpMarket.Api.Services;

public interface IAuthService
{
    Task<Resultado<LoginResponse>> EntrarAsync(LoginRequest r);
    /// <summary>null se o token não existe, venceu ou o usuário está inativo.</summary>
    Task<Usuario?> ValidarSessaoAsync(string token);
    Task<Resultado<UsuarioLogadoResponse>> ObterLogadoAsync(Guid usuarioId);
    Task SairAsync(string token);
    Task<Resultado<bool>> TrocarSenhaAsync(Guid usuarioId, string tokenAtual, TrocarSenhaRequest r);
}
