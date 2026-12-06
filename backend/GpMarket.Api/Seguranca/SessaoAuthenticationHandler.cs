using System.Security.Claims;
using System.Text.Encodings.Web;
using GpMarket.Api.Data;
using GpMarket.Api.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace GpMarket.Api.Seguranca;

/// <summary>Lê "Authorization: Bearer {token}" e confere a sessão guardada no banco.</summary>
public class SessaoAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IAuthService auth)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string Esquema = "Sessao";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var cabecalho = Request.Headers.Authorization.ToString();
        if (!cabecalho.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();

        var token = cabecalho["Bearer ".Length..].Trim();
        var usuario = token.Length == 0 ? null : await auth.ValidarSessaoAsync(token);
        if (usuario is null) return AuthenticateResult.Fail("Sessão inválida ou expirada.");

        var identidade = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Role, EnumTextos.PapelUsuario[usuario.Papel]),
            new Claim(UsuarioLogado.ClaimToken, token),
        ], Esquema);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identidade), Esquema));
    }
}
