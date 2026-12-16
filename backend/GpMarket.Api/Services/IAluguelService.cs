using GpMarket.Api.Dtos;

namespace GpMarket.Api.Services;

public interface IAluguelService
{
    // Dono da barraca (app)
    Task<Resultado<List<DisponibilidadeItemResponse>>> DisponibilidadeAsync(Guid barracaId);
    Task<Resultado<AluguelResponse>> CriarAsync(Guid barracaId, Guid usuarioId, CriarAluguelRequest request);
    Task<Resultado<List<AluguelResponse>>> ListarAsync(Guid barracaId, string? status);
    Task<Resultado<List<AluguelResponse>>> ListarEncerradosAReceberAsync(Guid barracaId);
    Task<AluguelResponse?> ObterAsync(Guid id);
    Task<Resultado<AluguelResponse>> FinalizarAsync(Guid id, Guid usuarioId, FinalizarAluguelRequest request);
    Task<Resultado<AluguelResponse>> CancelarAsync(Guid id, Guid usuarioId);
    Task<Resultado<AluguelResponse>> ReceberAsync(Guid id, FormaPagamentoRequest request);
    Task<Resultado<AluguelResponse>> TrocarFormaPagamentoAsync(Guid id, FormaPagamentoRequest request);
    Task<Resultado<AluguelResponse>> TrocarTelefoneClienteAsync(Guid id, ClienteTelefoneRequest request);
    Task<Resultado<AluguelResponse>> DesfazerPedidoEncerramentoAsync(Guid id);

    // Cliente (link do QR code)
    Task<Resultado<AluguelPublicoResponse>> ObterPublicoAsync(string codigoAcesso);
    Task<Resultado<bool>> RegistrarLocalizacaoAsync(string codigoAcesso, LocalizacaoRequest request);
    Task<Resultado<bool>> PedirEncerramentoAsync(string codigoAcesso);
    Task<Resultado<bool>> DesfazerPedidoEncerramentoAsync(string codigoAcesso);
}
