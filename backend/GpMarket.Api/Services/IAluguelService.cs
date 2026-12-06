using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IAluguelService
{
    // Dono da barraca (app)
    Task<Resultado<List<DisponibilidadeItemResponse>>> DisponibilidadeAsync(Guid barracaId);
    Task<Resultado<AluguelResponse>> CriarAsync(Guid barracaId, CriarAluguelRequest request);
    Task<Resultado<List<AluguelResponse>>> ListarAsync(Guid barracaId, string? status);
    Task<AluguelResponse?> ObterAsync(Guid id);
    Task<Resultado<AluguelResponse>> FinalizarAsync(Guid id, FinalizarAluguelRequest request);
    Task<Resultado<AluguelResponse>> CancelarAsync(Guid id);
    Task<Resultado<AluguelResponse>> DesfazerPedidoEncerramentoAsync(Guid id);

    // Cliente (link do QR code)
    Task<Resultado<AluguelPublicoResponse>> ObterPublicoAsync(string codigoAcesso);
    Task<Resultado<bool>> RegistrarLocalizacaoAsync(string codigoAcesso, LocalizacaoRequest request);
    Task<Resultado<bool>> PedirEncerramentoAsync(string codigoAcesso);
    Task<Resultado<bool>> DesfazerPedidoEncerramentoAsync(string codigoAcesso);
}
