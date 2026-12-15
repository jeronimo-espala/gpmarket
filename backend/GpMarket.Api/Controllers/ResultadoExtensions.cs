using GpMarket.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace GpMarket.Api.Controllers;

public static class ResultadoExtensions
{
    /// <summary>
    /// Converte o <see cref="Resultado{T}"/> do Service em resposta HTTP: 200 com o valor,
    /// ou o status da falha com um ProblemDetails contendo a mensagem.
    /// </summary>
    public static ActionResult<T> Responder<T>(this ControllerBase controller, Resultado<T> resultado)
    {
        if (resultado.Sucesso)
            return controller.Ok(resultado.Valor);

        var status = resultado.Falha switch
        {
            TipoFalha.NaoEncontrado => StatusCodes.Status404NotFound,
            TipoFalha.Invalido => StatusCodes.Status400BadRequest,
            TipoFalha.Conflito => StatusCodes.Status409Conflict,
            TipoFalha.Expirado => StatusCodes.Status410Gone,
            TipoFalha.NaoAutorizado => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status500InternalServerError
        };
        return controller.Problem(detail: resultado.Mensagem, statusCode: status);
    }
}
