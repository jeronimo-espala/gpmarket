using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>Celulares do dono que recebem as notificações da barraca.</summary>
[ApiController]
public class DispositivosController(IDispositivoService service) : ControllerBase
{
    // PUT api/barracas/{barracaId}/dispositivos  { "tokenPush": "ExponentPushToken[...]", "plataforma": "android" }
    // Chamado pelo app sempre que abre a barraca: cria ou confirma o celular.
    [AcessoBarraca(OrigemBarraca.Barraca, "barracaId")]
    [HttpPut("api/barracas/{barracaId:guid}/dispositivos")]
    public async Task<IActionResult> Registrar(Guid barracaId, RegistrarDispositivoRequest request)
    {
        var resultado = await service.RegistrarAsync(barracaId, User.UsuarioId(), request);
        return resultado.Sucesso ? NoContent() : this.Responder(resultado).Result!;
    }
}
