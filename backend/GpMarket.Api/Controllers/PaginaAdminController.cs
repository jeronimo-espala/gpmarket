using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

/// <summary>
/// Página web do administrador (wwwroot/admin). É HTML estático: o login e as chamadas
/// a api/admin são feitos pelo JS da própria página, então a rota é anônima.
/// </summary>
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class PaginaAdminController(IWebHostEnvironment env) : ControllerBase
{
    [HttpGet("admin")]
    public IActionResult Abrir()
    {
        Response.Headers.CacheControl = "no-cache";
        return PhysicalFile(Path.Combine(env.WebRootPath, "admin", "index.html"), "text/html; charset=utf-8");
    }
}
