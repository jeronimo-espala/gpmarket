using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IUsuarioAdminService
{
    Task<Resultado<List<UsuarioAdminResponse>>> ListarAsync(string? papel, string? busca);
    Task<Resultado<UsuarioAdminResponse>> ObterAsync(Guid id);
    Task<Resultado<UsuarioAdminResponse>> CriarAsync(UsuarioAdminRequest request);
    Task<Resultado<UsuarioAdminResponse>> AtualizarAsync(Guid id, UsuarioAdminRequest request);
    Task<Resultado<bool>> RedefinirSenhaAsync(Guid id, RedefinirSenhaRequest request);
}
