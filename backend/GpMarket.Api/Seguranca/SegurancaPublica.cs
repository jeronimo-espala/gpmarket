using System.Net;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Seguranca;

/// <summary>
/// Proteções da API, que fica aberta na internet pelo túnel: a página do QR (/a/{codigo}),
/// os arquivos dela (/cliente), as páginas do admin (/admin) e do dono (/painel) e todas as rotas de API (as do dono
/// protegidas por login). Tudo, menos o Swagger, recebe cabeçalhos e erro genérico.
///
/// - Limite de requisições por IP (rotas públicas e login) e por usuário (troca de senha): segura chute de códigos, robôs e spam de pedidos.
/// - Cabeçalhos de segurança: CSP estrita (a página só roda scripts e estilos dela mesma),
///   sem iframe, sem referer (o código do aluguel está no endereço), sem cache.
/// - Swagger só pela rede local: requisição que chegue por um proxy/túnel (cloudflared etc.)
///   não alcança /swagger. As demais rotas passam pelo túnel e se protegem com login.
/// - Erro inesperado em qualquer rota (exceto Swagger) vira um 500 genérico, sem detalhes internos.
/// </summary>
public static class SegurancaPublica
{
    public const string PoliticaLeitura = "publico-leitura";
    public const string PoliticaEscrita = "publico-escrita";
    public const string PoliticaLogin = "login";
    public const string PoliticaTrocaSenha = "troca-senha";

    // Por IP e por minuto. Folgado porque, na praia, muitos celulares saem pelo mesmo IP da
    // operadora (CGNAT): a página faz ~2 leituras por minuto e o cliente escreve poucas vezes.
    private const int LeiturasPorMinuto = 60;
    private const int EscritasPorMinuto = 20;
    private const int LoginsPorMinuto = 10;
    private const int TrocasDeSenhaPorMinuto = 5;

    private static readonly string[] PrefixosPaginas = ["/a", "/cliente", "/admin", "/painel"];

    // Cabeçalhos que um proxy/túnel acrescenta. O app do dono fala direto com a API na rede local.
    private static readonly string[] CabecalhosDeProxy = ["X-Forwarded-For", "Forwarded", "CF-Connecting-IP", "X-Real-IP"];

    private const string CspPagina =
        "default-src 'none'; script-src 'self'; style-src 'self'; font-src 'self'; img-src 'self'; " +
        "connect-src 'self'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'; " +
        "require-trusted-types-for 'script'";

    private const string CspApi = "default-src 'none'; frame-ancestors 'none'";

    /// <summary>Só o Swagger é barrado quando a requisição vem por proxy/túnel.</summary>
    public static bool BloqueiaVindoDeFora(PathString caminho) =>
        caminho.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase);

    /// <summary>Páginas web (QR do cliente, admin e painel do dono): levam a CSP estrita de página.</summary>
    public static bool EhPaginaWeb(PathString caminho) =>
        PrefixosPaginas.Any(p => caminho.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));

    /// <summary>Cabeçalhos de segurança e erro genérico valem para tudo, menos o Swagger (só rede local, e precisa dos próprios scripts).</summary>
    public static bool AplicaProtecao(PathString caminho) => !BloqueiaVindoDeFora(caminho);

    /// <summary>Qual CSP a rota recebe (null = nenhuma).</summary>
    public static string? CspDaRota(PathString caminho) =>
        !AplicaProtecao(caminho) ? null : EhPaginaWeb(caminho) ? CspPagina : CspApi;

    public static IServiceCollection AddSegurancaPublica(this IServiceCollection services, IConfiguration config)
    {
        // O IP real do cliente vem do cabeçalho do proxy, aceito só quando a conexão chega de um
        // proxy conhecido: a própria máquina (cloudflared) e os IPs de Seguranca:ProxiesConfiaveis
        // (em produção, o Caddy, que roda em outro container). Sem isso, todos os clientes
        // dividiriam o limite por IP do proxy.
        var proxies = config.GetSection("Seguranca:ProxiesConfiaveis").Get<string[]>() ?? [];
        services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardLimit = 1;
            foreach (var ip in proxies)
                o.KnownProxies.Add(IPAddress.Parse(ip));
        });

        services.AddRateLimiter(o =>
        {
            o.AddPolicy(PoliticaLeitura, ctx => PorIp(ctx, LeiturasPorMinuto));
            o.AddPolicy(PoliticaEscrita, ctx => PorIp(ctx, EscritasPorMinuto));
            o.AddPolicy(PoliticaLogin, ctx => PorIp(ctx, LoginsPorMinuto));
            o.AddPolicy(PoliticaTrocaSenha, ctx => PorUsuarioOuIp(ctx, TrocasDeSenhaPorMinuto));
            o.OnRejected = async (ctx, ct) =>
            {
                var http = ctx.HttpContext;
                http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(SegurancaPublica))
                    .LogWarning("Limite de requisições atingido: {Ip} {Metodo} {Caminho}",
                        http.Connection.RemoteIpAddress, http.Request.Method, http.Request.Path);
                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var espera))
                    http.Response.Headers.RetryAfter = ((int)Math.Ceiling(espera.TotalSeconds)).ToString();
                http.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                await http.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = "Muitas tentativas. Espere um minuto e tente de novo."
                }, ct);
            };
        });

        return services;
    }

    /// <summary>Chave da partição: o usuário logado (claim NameIdentifier) ou, sem ele, o IP.</summary>
    public static string ChaveUsuarioOuIp(HttpContext ctx) =>
        ctx.User.FindFirstValue(ClaimTypes.NameIdentifier) is { Length: > 0 } id
            ? "u:" + id
            : "ip:" + (ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip");

    private static RateLimitPartition<string> PorUsuarioOuIp(HttpContext ctx, int limite) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ChaveUsuarioOuIp(ctx),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = limite, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 });

    private static RateLimitPartition<string> PorIp(HttpContext ctx, int limite) =>
        RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "sem-ip",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limite,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });

    /// <summary>Vai antes de tudo no pipeline (antes de UseForwardedHeaders consumir os cabeçalhos).</summary>
    public static WebApplication UseSegurancaPublica(this WebApplication app)
    {
        var soRedeLocalParaDono = app.Configuration.GetValue("Seguranca:RotasDoDonoSoNaRedeLocal", true);
        var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(SegurancaPublica));

        app.Use(async (ctx, next) =>
        {
            var protegida = AplicaProtecao(ctx.Request.Path);

            if (BloqueiaVindoDeFora(ctx.Request.Path) && soRedeLocalParaDono && CabecalhosDeProxy.Any(ctx.Request.Headers.ContainsKey))
            {
                // 404, e não 403: de fora, o Swagger simplesmente não existe.
                ctx.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
            }

            ctx.Response.OnStarting(() =>
            {
                var h = ctx.Response.Headers;
                h.XContentTypeOptions = "nosniff";
                h.XFrameOptions = "DENY";
                h["Referrer-Policy"] = "no-referrer";
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                if (protegida)
                {
                    h.ContentSecurityPolicy = CspDaRota(ctx.Request.Path);
                    h["Permissions-Policy"] = "geolocation=(self), camera=(), microphone=(), payment=(), usb=()";
                    if (ctx.Request.IsHttps) h.StrictTransportSecurity = "max-age=31536000";
                }
                return Task.CompletedTask;
            });

            if (!protegida)
            {
                await next();
                return;
            }

            try
            {
                await next();
            }
            catch (BadHttpRequestException ex) when (!ctx.Response.HasStarted)
            {
                // Corpo grande demais, requisição malformada etc.: o status vem do próprio servidor.
                ctx.Response.Clear();
                ctx.Response.StatusCode = ex.StatusCode;
            }
            catch (Exception ex) when (!ctx.Response.HasStarted)
            {
                // Não deixa a página de erro detalhada do ambiente de desenvolvimento vazar pela internet.
                logger.LogError(ex, "Erro na rota {Caminho}", ctx.Request.Path);
                ctx.Response.Clear();
                ctx.Response.StatusCode = StatusCodes.Status500InternalServerError;
                await ctx.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Detail = "Algo deu errado. Tente de novo em instantes."
                });
            }
        });

        app.UseForwardedHeaders();
        return app;
    }
}
