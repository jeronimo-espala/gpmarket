using GpMarket.Api.Dtos;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>
/// Rotas abertas ao cliente, chamadas pela página web que ele abre ao ler o QR code.
/// Sem login: o acesso é pelo codigo_acesso do aluguel, que só vale enquanto ele está ativo.
/// </summary>
[ApiController]
[Route("api/publico/alugueis/{codigoAcesso}")]
public class AlugueisPublicoController(IAluguelService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<AluguelPublicoResponse>> Obter(string codigoAcesso)
        => this.Responder(await service.ObterPublicoAsync(codigoAcesso));

    [HttpPut("localizacao")]
    public async Task<IActionResult> RegistrarLocalizacao(string codigoAcesso, LocalizacaoRequest request)
    {
        var resultado = await service.RegistrarLocalizacaoAsync(codigoAcesso, request);
        return resultado.Sucesso ? NoContent() : this.Responder(resultado).Result!;
    }
}
