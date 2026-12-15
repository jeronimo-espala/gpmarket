using System.Security.Claims;

namespace GpMarket.Api.Seguranca;

public static class UsuarioLogado
{
    public const string ClaimToken = "token";

    public static Guid UsuarioId(this ClaimsPrincipal u) =>
        Guid.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static string Token(this ClaimsPrincipal u) => u.FindFirstValue(ClaimToken)!;
}
