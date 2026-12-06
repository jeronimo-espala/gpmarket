using GpMarket.Api.Dtos;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GpMarket.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAuthService service, IDispositivoService dispositivos, ILogger<AuthController> logger) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(SegurancaPublica.PoliticaLogin)]
    public async Task<ActionResult<LoginResponse>> Entrar(LoginRequest request)
        => this.Responder(await service.EntrarAsync(request));

    // Com TokenPush, o celular também deixa de receber notificações de todas as barracas.
    [HttpPost("logout")]
    public async Task<IActionResult> Sair(LogoutRequest? request)
    {
        // Primeiro o push, depois a sessão; falha na limpeza do push nunca impede o logout.
        if (!string.IsNullOrWhiteSpace(request?.TokenPush))
        {
            try
            {
                await dispositivos.RemoverTokenAsync(request.TokenPush);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Não foi possível remover o token de push no logout.");
            }
        }
        await service.SairAsync(User.Token());
        return NoContent();
    }

    [HttpGet("eu")]
    public async Task<ActionResult<UsuarioLogadoResponse>> Eu()
        => this.Responder(await service.ObterLogadoAsync(User.UsuarioId()));

    // Cada chamada roda PBKDF2: sem limite, um token roubado viraria um oráculo da senha atual.
    [HttpPut("senha")]
    [EnableRateLimiting(SegurancaPublica.PoliticaTrocaSenha)]
    public async Task<IActionResult> TrocarSenha(TrocarSenhaRequest request)
    {
        var resultado = await service.TrocarSenhaAsync(User.UsuarioId(), User.Token(), request);
        if (!resultado.Sucesso) return this.Responder(resultado).Result!;
        return NoContent();
    }
}
