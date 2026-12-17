using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;

namespace GpMarket.Api.Services;

public interface IBarracaService
{
    /// <summary>Só as barracas em que o usuário é dono ou ajudante.</summary>
    Task<List<BarracaResponse>> ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas);
    Task<BarracaResponse?> ObterAsync(Guid id, PapelNaBarraca papel);

    /// <returns>null quando a barraca não existe.</returns>
    Task<BarracaResponse?> AtualizarAsync(Guid id, BarracaRequest request, PapelNaBarraca papel);

    /// <summary>Só o dono troca; vale para a barraca toda até alguém trocar de novo.</summary>
    Task<Resultado<BarracaResponse>> TrocarModoAsync(Guid id, string modo, PapelNaBarraca papel);
}
