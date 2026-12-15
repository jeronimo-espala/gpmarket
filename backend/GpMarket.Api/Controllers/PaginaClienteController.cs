using GpMarket.Api.Seguranca;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace GpMarket.Api.Controllers;

/// <summary>
/// Página web que o cliente abre ao ler o QR code (o linkCliente do aluguel).
/// É um HTML estático (wwwroot/cliente): ele mesmo chama as rotas de api/publico.
/// </summary>
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
[EnableRateLimiting(SegurancaPublica.PoliticaLeitura)]
public class PaginaClienteController(IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("a/{codigoAcesso}")]
    public IActionResult Abrir(string codigoAcesso)
    {
        // Sempre busca a versão nova da página; os dados vêm da API, não do cache.
        Response.Headers.CacheControl = "no-cache";
        return PhysicalFile(Path.Combine(env.WebRootPath, "cliente", "index.html"), "text/html; charset=utf-8");
    }
}
