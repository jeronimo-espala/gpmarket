using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>Rotas usadas pelo dono da barraca no app.</summary>
[ApiController]
public class AlugueisController(IAluguelService service) : ControllerBase
{
    // GET api/barracas/{barracaId}/disponibilidade
    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]
    [HttpGet("api/barracas/{barracaId:guid}/disponibilidade")]
    public async Task<ActionResult<List<DisponibilidadeItemResponse>>> Disponibilidade(Guid barracaId)
        => this.Responder(await service.DisponibilidadeAsync(barracaId));

    // GET api/barracas/{barracaId}/alugueis?status=ativo
    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]
    [HttpGet("api/barracas/{barracaId:guid}/alugueis")]
    public async Task<ActionResult<List<AluguelResponse>>> Listar(Guid barracaId, [FromQuery] string? status)
        => this.Responder(await service.ListarAsync(barracaId, status));

    // Encerrados nos últimos 7 dias que o dono ainda não confirmou como recebidos.
    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]
    [HttpGet("api/barracas/{barracaId:guid}/alugueis/a-receber")]
    public async Task<ActionResult<List<AluguelResponse>>> ListarEncerradosAReceber(Guid barracaId)
        => this.Responder(await service.ListarEncerradosAReceberAsync(barracaId));

    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]
    [HttpPost("api/barracas/{barracaId:guid}/alugueis")]
    public async Task<ActionResult<AluguelResponse>> Criar(Guid barracaId, CriarAluguelRequest request)
    {
        var resultado = await service.CriarAsync(barracaId, User.UsuarioId(), request);
        if (!resultado.Sucesso) return this.Responder(resultado);
        return CreatedAtAction(nameof(Obter), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpGet("api/alugueis/{id:guid}")]
    public async Task<ActionResult<AluguelResponse>> Obter(Guid id)
    {
        var aluguel = await service.ObterAsync(id);
        return aluguel is null ? NotFound() : Ok(aluguel);
    }

    // Body opcional: { "valorTotal": 70.00 } quando o valor foi negociado com o cliente.
    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpPost("api/alugueis/{id:guid}/finalizar")]
    public async Task<ActionResult<AluguelResponse>> Finalizar(Guid id, FinalizarAluguelRequest? request)
        => this.Responder(await service.FinalizarAsync(id, User.UsuarioId(), request ?? new FinalizarAluguelRequest(null)));

    // O dono confirmou que recebeu ("Recebi"); repetir não muda a hora do primeiro recebimento.
    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpPost("api/alugueis/{id:guid}/recebido")]
    public async Task<ActionResult<AluguelResponse>> Receber(Guid id, FormaPagamentoRequest request)
        => this.Responder(await service.ReceberAsync(id, request));

    // Corrige a forma de pagamento sem mexer em quando foi pago.
    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpPut("api/alugueis/{id:guid}/forma-pagamento")]
    public async Task<ActionResult<AluguelResponse>> TrocarFormaPagamento(Guid id, FormaPagamentoRequest request)
        => this.Responder(await service.TrocarFormaPagamentoAsync(id, request));

    // Celular do cliente, digitado na tela do Pix na hora de mandar pelo WhatsApp.
    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpPut("api/alugueis/{id:guid}/cliente-telefone")]
    public async Task<ActionResult<AluguelResponse>> TrocarTelefoneCliente(Guid id, ClienteTelefoneRequest request)
        => this.Responder(await service.TrocarTelefoneClienteAsync(id, request));

    // O cliente pediu para encerrar pela página do QR, mas avisou o dono que vai ficar mais.
    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpDelete("api/alugueis/{id:guid}/pedido-encerramento")]
    public async Task<ActionResult<AluguelResponse>> DesfazerPedidoEncerramento(Guid id)
        => this.Responder(await service.DesfazerPedidoEncerramentoAsync(id));

    [AcessoBarraca(OrigemBarraca.Aluguel, "id")]
    [HttpPost("api/alugueis/{id:guid}/cancelar")]
    public async Task<ActionResult<AluguelResponse>> Cancelar(Guid id)
        => this.Responder(await service.CancelarAsync(id, User.UsuarioId()));
}
