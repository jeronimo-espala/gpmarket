using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IBarracaService
{
    Task<List<BarracaResponse>> ListarAsync(string? busca, bool apenasAtivas);
    Task<BarracaResponse?> ObterAsync(Guid id);
    Task<BarracaResponse> CriarAsync(BarracaRequest request);

    /// <returns>null quando a barraca não existe.</returns>
    Task<BarracaResponse?> AtualizarAsync(Guid id, BarracaRequest request);

    /// <returns>false quando a barraca não existe.</returns>
    Task<bool> ExcluirAsync(Guid id);
}
