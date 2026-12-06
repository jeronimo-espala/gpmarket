using GpMarket.Api.Seguranca;

namespace GpMarket.Api.Repositories;

public interface IAcessoBarracaRepository
{
    Task<Guid?> BarracaDoItemAsync(Guid itemId);
    Task<Guid?> BarracaDoPrecoAsync(Guid precoId);
    Task<Guid?> BarracaDoAluguelAsync(Guid aluguelId);

    /// <returns>null quando o usuário não tem vínculo com a barraca.</returns>
    Task<PapelNaBarraca?> PapelAsync(Guid usuarioId, Guid barracaId);
}
