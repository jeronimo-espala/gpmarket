using GpMarket.Api.Dtos;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers.Admin;

[ApiController]
[Route("api/admin/usuarios")]
[Authorize(Roles = "admin")]
public class UsuariosAdminController(IUsuarioAdminService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<UsuarioAdminResponse>>> Listar([FromQuery] string? papel, [FromQuery] string? busca)
        => this.Responder(await service.ListarAsync(papel, busca));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<UsuarioAdminResponse>> Obter(Guid id)
        => this.Responder(await service.ObterAsync(id));

    [HttpPost]
    public async Task<ActionResult<UsuarioAdminResponse>> Criar(UsuarioAdminRequest request)
    {
        var r = await service.CriarAsync(request);
        return r.Sucesso ? CreatedAtAction(nameof(Obter), new { id = r.Valor!.Id }, r.Valor) : this.Responder(r);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<UsuarioAdminResponse>> Atualizar(Guid id, UsuarioAdminRequest request)
        => this.Responder(await service.AtualizarAsync(id, request));

    [HttpPut("{id:guid}/senha")]
    public async Task<IActionResult> RedefinirSenha(Guid id, RedefinirSenhaRequest request)
    {
        var r = await service.RedefinirSenhaAsync(id, request);
        return r.Sucesso ? NoContent() : this.Responder(r).Result!;
    }
}
