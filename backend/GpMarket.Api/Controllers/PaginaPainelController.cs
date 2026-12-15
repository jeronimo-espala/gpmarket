using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>
/// Página web do dono da barraca (wwwroot/painel). É HTML estático: o login e as chamadas
/// a api/painel são feitos pelo JS da própria página, então a rota é anônima.
/// </summary>
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class PaginaPainelController(IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("painel")]
    public IActionResult Abrir()
    {
        Response.Headers.CacheControl = "no-cache";
        return PhysicalFile(Path.Combine(env.WebRootPath, "painel", "index.html"), "text/html; charset=utf-8");
    }
}
