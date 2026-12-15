using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>Cadastro dos itens da barraca (guarda-sol, cadeira...) e dos preços de cada item.</summary>
[ApiController]
public class BarracaItensController(IBarracaItemService service) : ControllerBase
{
    // ---------- Itens ----------

    // GET api/barracas/{barracaId}/itens?apenasAtivos=true
    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]
    [HttpGet("api/barracas/{barracaId:guid}/itens")]
    public async Task<ActionResult<List<BarracaItemResponse>>> Listar(
        Guid barracaId, [FromQuery] bool apenasAtivos = false)
        => this.Responder(await service.ListarAsync(barracaId, apenasAtivos));

    [AcessoBarraca(OrigemBarraca.Item, "id")]
    [HttpGet("api/itens/{id:guid}")]
    public async Task<ActionResult<BarracaItemResponse>> Obter(Guid id)
    {
        var item = await service.ObterAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId", soDono: true)]
    [HttpPost("api/barracas/{barracaId:guid}/itens")]
    public async Task<ActionResult<BarracaItemResponse>> Criar(Guid barracaId, BarracaItemRequest request)
    {
        var resultado = await service.CriarAsync(barracaId, request);
        if (!resultado.Sucesso) return this.Responder(resultado);
        return CreatedAtAction(nameof(Obter), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [AcessoBarraca(OrigemBarraca.Item, "id", soDono: true)]
    [HttpPut("api/itens/{id:guid}")]
    public async Task<ActionResult<BarracaItemResponse>> Atualizar(Guid id, BarracaItemRequest request)
        => this.Responder(await service.AtualizarAsync(id, request));

    [AcessoBarraca(OrigemBarraca.Item, "id", soDono: true)]
    [HttpDelete("api/itens/{id:guid}")]
    public async Task<IActionResult> Excluir(Guid id)
    {
        var resultado = await service.ExcluirAsync(id);
        return resultado.Sucesso ? NoContent() : this.Responder(resultado).Result!;
    }

    // ---------- Reposição do dia ----------

    // POST api/itens/{id}/reposicoes  { "quantidade": 10 }  (negativo retira)
    [AcessoBarraca(OrigemBarraca.Item, "id", soDono: true)]
    [HttpPost("api/itens/{id:guid}/reposicoes")]
    public async Task<ActionResult<BarracaItemResponse>> Repor(Guid id, ReposicaoRequest request)
        => this.Responder(await service.RegistrarReposicaoAsync(id, User.UsuarioId(), request));

    // ---------- Preços ----------

    [AcessoBarraca(OrigemBarraca.Item, "itemId", soDono: true)]
    [HttpPost("api/itens/{itemId:guid}/precos")]
    public async Task<ActionResult<BarracaPrecoResponse>> CriarPreco(Guid itemId, BarracaPrecoRequest request)
    {
        var resultado = await service.CriarPrecoAsync(itemId, request);
        if (!resultado.Sucesso) return this.Responder(resultado);
        // O preço é consultado pelo item, que já traz a lista de preços.
        return CreatedAtAction(nameof(Obter), new { id = itemId }, resultado.Valor);
    }

    [AcessoBarraca(OrigemBarraca.Preco, "id", soDono: true)]
    [HttpPut("api/precos/{id:guid}")]
    public async Task<ActionResult<BarracaPrecoResponse>> AtualizarPreco(Guid id, BarracaPrecoRequest request)
        => this.Responder(await service.AtualizarPrecoAsync(id, request));

    [AcessoBarraca(OrigemBarraca.Preco, "id", soDono: true)]
    [HttpDelete("api/precos/{id:guid}")]
    public async Task<IActionResult> ExcluirPreco(Guid id)
    {
        var resultado = await service.ExcluirPrecoAsync(id);
        return resultado.Sucesso ? NoContent() : this.Responder(resultado).Result!;
    }
}
