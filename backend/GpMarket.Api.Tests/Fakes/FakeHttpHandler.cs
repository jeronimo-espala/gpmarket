using System.Net;
using System.Text;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Grava o corpo de cada requisição e devolve a resposta configurada.</summary>
public class FakeHttpHandler(Func<HttpRequestMessage, string, HttpResponseMessage> responder) : HttpMessageHandler
{
    public List<string> Corpos { get; } = [];

    /// <summary>Responde "ok" para cada mensagem do lote.</summary>
    public static FakeHttpHandler TudoOk() => new((_, corpo) =>
    {
        var qtd = System.Text.Json.JsonDocument.Parse(corpo).RootElement.GetArrayLength();
        var tickets = string.Join(",", Enumerable.Range(0, qtd).Select(i => $$"""{"status":"ok","id":"r{{i}}"}"""));
        return Json(HttpStatusCode.OK, $$"""{"data":[{{tickets}}]}""");
    });

    public static HttpResponseMessage Json(HttpStatusCode status, string json) =>
        new(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var corpo = await request.Content!.ReadAsStringAsync(ct);
        Corpos.Add(corpo);
        return responder(request, corpo);
    }
}
