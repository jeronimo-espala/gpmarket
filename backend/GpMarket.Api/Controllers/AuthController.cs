using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GpMarket.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService service) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(SegurancaPublica.PoliticaLogin)]
    public async Task<ActionResult<LoginResponse>> Entrar(LoginRequest request)
        => this.Responder(await service.EntrarAsync(request));

    // O TokenPush (remoção do aparelho nas notificações) entra na tarefa das notificações.
    [HttpPost("logout")]
    public async Task<IActionResult> Sair(LogoutRequest? request)
    {
        await service.SairAsync(User.Token());
        return NoContent();
    }

    [HttpGet("eu")]
    public async Task<ActionResult<UsuarioLogadoResponse>> Eu()
        => this.Responder(await service.ObterLogadoAsync(User.UsuarioId()));

    [HttpPut("senha")]
    public async Task<IActionResult> TrocarSenha(TrocarSenhaRequest request)
    {
        var resultado = await service.TrocarSenhaAsync(User.UsuarioId(), User.Token(), request);
        if (!resultado.Sucesso) return this.Responder(resultado).Result!;
        return NoContent();
    }
}
