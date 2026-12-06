using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GpMarket.Api.Controllers;

/// <summary>
/// Rotas abertas ao cliente, chamadas pela página web que ele abre ao ler o QR code.
/// Sem login: o acesso é pelo codigo_acesso do aluguel, que só vale enquanto ele está ativo.
/// Proteções (ver Seguranca/SegurancaPublica.cs): limite de requisições por IP, corpo pequeno,
/// só a própria página pode chamar (sem CORS) e nada fica em cache.
/// </summary>
[AllowAnonymous]
[ApiController]
[Route("api/publico/alugueis/{codigoAcesso}")]
[DisableCors]
[RequestSizeLimit(1024)]
[EnableRateLimiting(SegurancaPublica.PoliticaLeitura)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class AlugueisPublicoController(IAluguelService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AluguelPublicoResponse>> Obter(string codigoAcesso)
        => this.Responder(await service.ObterPublicoAsync(codigoAcesso));

    [HttpPut("localizacao")]
    [EnableRateLimiting(SegurancaPublica.PoliticaEscrita)]
    public async Task<IActionResult> RegistrarLocalizacao(string codigoAcesso, LocalizacaoRequest request)
        => SemConteudo(await service.RegistrarLocalizacaoAsync(codigoAcesso, request));

    // Cliente quer encerrar: o dono vê no app e vai cobrar (ou o cliente vai até a barraca).
    [HttpPut("pedido-encerramento")]
    [EnableRateLimiting(SegurancaPublica.PoliticaEscrita)]
    public async Task<IActionResult> PedirEncerramento(string codigoAcesso)
        => SemConteudo(await service.PedirEncerramentoAsync(codigoAcesso));

    // Mudou de ideia: vai ficar mais. O tempo volta a contar desde o início.
    [HttpDelete("pedido-encerramento")]
    [EnableRateLimiting(SegurancaPublica.PoliticaEscrita)]
    public async Task<IActionResult> DesfazerPedidoEncerramento(string codigoAcesso)
        => SemConteudo(await service.DesfazerPedidoEncerramentoAsync(codigoAcesso));

    private IActionResult SemConteudo(Resultado<bool> resultado)
        => resultado.Sucesso ? NoContent() : this.Responder(resultado).Result!;
}
