using GpMarket.Api.Dtos;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/barracas")]
[Authorize(Roles = "admin")]
public class BarracasAdminController(IBarracaAdminService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<BarracaAdminResponse>>> Listar([FromQuery] string? busca)
        => Ok(await service.ListarAsync(busca));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BarracaAdminResponse>> Obter(Guid id)
        => this.Responder(await service.ObterAsync(id));

    [HttpPost]
    public async Task<ActionResult<BarracaAdminResponse>> Criar(BarracaAdminRequest request)
    {
        var r = await service.CriarAsync(request);
        return r.Sucesso ? CreatedAtAction(nameof(Obter), new { id = r.Valor!.Id }, r.Valor) : this.Responder(r);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BarracaAdminResponse>> Atualizar(Guid id, BarracaAdminRequest request)
        => this.Responder(await service.AtualizarAsync(id, request));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var r = await service.ExcluirAsync(id);
        return r.Sucesso ? NoContent() : this.Responder(r).Result!;
    }
}
