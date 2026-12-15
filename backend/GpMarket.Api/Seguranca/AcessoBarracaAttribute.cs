using GpMarket.Api.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace GpMarket.Api.Seguranca;

public enum PapelNaBarraca { Dono, Ajudante }

public enum OrigemBarraca { Barraca, Item, Preco, Aluguel }

public static class AcessoBarracaContexto
{
    internal const string Chave = "PapelNaBarraca";

    /// <summary>Papel do usuário logado na barraca da rota (gravado pelo filtro [AcessoBarraca]).</summary>
    public static PapelNaBarraca PapelNaBarraca(this HttpContext ctx) =>
        (PapelNaBarraca)ctx.Items[Chave]!;
}

/// <summary>
/// Só deixa passar quem é dono ou ajudante da barraca da rota. Sem vínculo e barraca inexistente
/// dão a mesma resposta (404), para um id alheio não se distinguir de um id que não existe.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class AcessoBarracaAttribute : TypeFilterAttribute
{
    public bool SoDono { get; }
    public OrigemBarraca Origem { get; }
    public string Parametro { get; }

    public AcessoBarracaAttribute(OrigemBarraca origem, string parametro, bool soDono = false)
        : base(typeof(AcessoBarracaFilter))
    {
        SoDono = soDono;
        Origem = origem;
        Parametro = parametro;
        Arguments = [origem, parametro, soDono];
    }

    public static (int? status, string? mensagem) Decidir(PapelNaBarraca? papel, bool soDono) => papel switch
    {
        null => (StatusCodes.Status404NotFound, "Barraca não encontrada."),
        PapelNaBarraca.Ajudante when soDono => (StatusCodes.Status403Forbidden, "Só o dono pode fazer isso."),
        _ => (null, null)
    };

    public class AcessoBarracaFilter(
        IAcessoBarracaRepository repository, OrigemBarraca origem, string parametro, bool soDono)
        : IAsyncActionFilter
    {
        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var http = context.HttpContext;
            PapelNaBarraca? papel = null;

            if (Guid.TryParse(context.RouteData.Values[parametro]?.ToString(), out var id))
            {
                Guid? barracaId = origem switch
                {
                    OrigemBarraca.Barraca => id,
                    OrigemBarraca.Item => await repository.BarracaDoItemAsync(id),
                    OrigemBarraca.Preco => await repository.BarracaDoPrecoAsync(id),
                    _ => await repository.BarracaDoAluguelAsync(id)
                };
                if (barracaId is { } b)
                    papel = await repository.PapelAsync(http.User.UsuarioId(), b);
            }

            var (status, mensagem) = Decidir(papel, soDono);
            if (status is { } s)
            {
                context.Result = new ObjectResult(new ProblemDetails { Status = s, Detail = mensagem })
                { StatusCode = s };
                return;
            }

            http.Items[AcessoBarracaContexto.Chave] = papel!.Value;
            await next();
        }
    }
}
