using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IBarracaAdminService
{
    Task<List<BarracaAdminResponse>> ListarAsync(string? busca);
    Task<Resultado<BarracaAdminResponse>> ObterAsync(Guid id);
    Task<Resultado<BarracaAdminResponse>> CriarAsync(BarracaAdminRequest request);
    Task<Resultado<BarracaAdminResponse>> AtualizarAsync(Guid id, BarracaAdminRequest request);
    Task<Resultado<bool>> ExcluirAsync(Guid id);
}
