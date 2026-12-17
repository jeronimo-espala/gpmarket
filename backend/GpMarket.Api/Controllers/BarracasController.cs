using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

[ApiController]
[Route("api/barracas")]
public class BarracasController(IBarracaService service) : ControllerBase
{
    // GET api/barracas?busca=xxx&apenasAtivas=true
    // Só traz as barracas do usuário logado (dono ou ajudante).
    [HttpGet]
    public async Task<ActionResult<List<BarracaResponse>>> Listar(
        [FromQuery] string? busca, [FromQuery] bool apenasAtivas = false)
        => Ok(await service.ListarAsync(User.UsuarioId(), busca, apenasAtivas));

    [HttpGet("{id:guid}")]
    [AcessoBarraca(OrigemBarraca.Barraca, "id")]
    public async Task<ActionResult<BarracaResponse>> Obter(Guid id)
    {
        var barraca = await service.ObterAsync(id, HttpContext.PapelNaBarraca());
        return barraca is null ? NotFound() : Ok(barraca);
    }

    [HttpPut("{id:guid}")]
    [AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]
    public async Task<ActionResult<BarracaResponse>> Atualizar(Guid id, BarracaRequest request)
    {
        var barraca = await service.AtualizarAsync(id, request, HttpContext.PapelNaBarraca());
        return barraca is null ? NotFound() : Ok(barraca);
    }

    // Só o dono troca o modo do dia; vale para a barraca toda até alguém trocar de novo.
    [HttpPut("{id:guid}/modo")]
    [AcessoBarraca(OrigemBarraca.Barraca, "id", soDono: true)]
    public async Task<ActionResult<BarracaResponse>> TrocarModo(Guid id, TrocarModoRequest request)
        => this.Responder(await service.TrocarModoAsync(id, request.Modo, HttpContext.PapelNaBarraca()));
}
