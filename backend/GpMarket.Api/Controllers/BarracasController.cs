using GpMarket.Api.Dtos;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

[ApiController]
[Route("api/barracas")]
public class BarracasController(IBarracaService service) : ControllerBase
{
    // GET api/barracas?busca=xxx&apenasAtivas=true
    [HttpGet]
    public async Task<ActionResult<List<BarracaResponse>>> Listar(
        [FromQuery] string? busca, [FromQuery] bool apenasAtivas = false)
        => Ok(await service.ListarAsync(busca, apenasAtivas));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BarracaResponse>> Obter(Guid id)
    {
        var barraca = await service.ObterAsync(id);
        return barraca is null ? NotFound() : Ok(barraca);
    }

    [HttpPost]
    public async Task<ActionResult<BarracaResponse>> Criar(BarracaRequest request)
    {
        var barraca = await service.CriarAsync(request);
        return CreatedAtAction(nameof(Obter), new { id = barraca.Id }, barraca);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<BarracaResponse>> Atualizar(Guid id, BarracaRequest request)
    {
        var barraca = await service.AtualizarAsync(id, request);
        return barraca is null ? NotFound() : Ok(barraca);
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
        => await service.ExcluirAsync(id) ? NoContent() : NotFound();
}
