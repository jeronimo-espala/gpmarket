using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services.Painel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>
/// Painel web do dono (página /painel): só leitura. Só usuário com papel dono, e só das barracas
/// de que é dono: ajudante e admin recebem 403; barraca alheia, 404.
/// </summary>
[ApiController]
[Authorize(Roles = "dono")]
[Route("api/painel")]
public class PainelController(IPainelService service) : ControllerBase
{
    [HttpGet("barracas")]
    public Task<List<PainelBarracaResponse>> Barracas() => service.BarracasAsync(User.UsuarioId());

    [AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]
    [HttpGet("barracas/{id:guid}/hoje")]
    public Task<HojeResponse> Hoje(Guid id) => service.HojeAsync(id);

    // ?de=AAAA-MM-DD&ate=AAAA-MM-DD (inclusivos, dia de Brasília). Sem datas: últimos 30 dias.
    [AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]
    [HttpGet("barracas/{id:guid}/financeiro")]
    public async Task<ActionResult<FinanceiroResponse>> Financeiro(Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
        => this.Responder(await service.FinanceiroAsync(id, de, ate));

    [AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]
    [HttpGet("barracas/{id:guid}/financeiro.csv")]
    public async Task<IActionResult> FinanceiroCsv(Guid id, [FromQuery] DateOnly? de, [FromQuery] DateOnly? ate)
    {
        var r = await service.FinanceiroCsvAsync(id, de, ate);
        if (!r.Sucesso) return this.Responder(r).Result!;
        return File(r.Valor.Conteudo, "text/csv; charset=utf-8", r.Valor.NomeArquivo);
    }
}
