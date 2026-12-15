using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IBarracaItemService
{
    Task<Resultado<List<BarracaItemResponse>>> ListarAsync(Guid barracaId, bool apenasAtivos);
    Task<BarracaItemResponse?> ObterAsync(Guid id);
    Task<Resultado<BarracaItemResponse>> CriarAsync(Guid barracaId, BarracaItemRequest request);
    Task<Resultado<BarracaItemResponse>> AtualizarAsync(Guid id, BarracaItemRequest request);

    /// <summary>Conflito quando o item já foi alugado: deve ser desativado, não excluído.</summary>
    Task<Resultado<bool>> ExcluirAsync(Guid id);

    /// <summary>Reforço (ou retirada) do estoque do item só para hoje.</summary>
    Task<Resultado<BarracaItemResponse>> RegistrarReposicaoAsync(Guid itemId, Guid usuarioId, ReposicaoRequest request);

    Task<Resultado<BarracaPrecoResponse>> CriarPrecoAsync(Guid itemId, BarracaPrecoRequest request);
    Task<Resultado<BarracaPrecoResponse>> AtualizarPrecoAsync(Guid id, BarracaPrecoRequest request);
    Task<Resultado<bool>> ExcluirPrecoAsync(Guid id);
}
