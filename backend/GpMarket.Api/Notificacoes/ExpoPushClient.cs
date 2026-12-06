using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GpMarket.Api.Notificacoes;

/// <summary>Uma notificação para um celular, no formato da API de push da Expo.</summary>
public record ExpoMensagem(
    string To,
    string Title,
    string Body,
    IReadOnlyDictionary<string, string> Data,
    string ChannelId,
    string Priority = "high",
    string Sound = "default");

/// <summary>
/// Cliente da API de push da Expo (https://docs.expo.dev/push-notifications/sending-notifications/).
/// A Expo entrega pelo FCM (Android) e pelo APNs (iPhone).
/// </summary>
public class ExpoPushClient(HttpClient http, ILogger<ExpoPushClient> logger)
{
    public const string Endereco = "https://exp.host";
    private const string Rota = "/--/api/v2/push/send";
    private const int MensagensPorRequisicao = 100; // limite da Expo

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Envia em lotes de 100. Devolve os tokens que a Expo diz não existirem mais
    /// (DeviceNotRegistered). Outros erros da Expo (ex.: InvalidCredentials quando a chave do
    /// Firebase não está na EAS) vêm com HTTP 200 e só vão para o log. Erro HTTP lança
    /// <see cref="HttpRequestException"/>.
    /// </summary>
    public async Task<IReadOnlyList<string>> EnviarAsync(IReadOnlyList<ExpoMensagem> mensagens, CancellationToken ct)
    {
        var invalidos = new List<string>();
        foreach (var lote in mensagens.Chunk(MensagensPorRequisicao))
        {
            using var resposta = await http.PostAsJsonAsync(Rota, lote, Json, ct);
            resposta.EnsureSuccessStatusCode();
            var corpo = await resposta.Content.ReadFromJsonAsync<RespostaEnvio>(Json, ct);

            foreach (var erro in corpo?.Errors ?? [])
                logger.LogWarning("Expo recusou o envio do push: {Codigo} {Mensagem}", erro.Code, erro.Message);

            // Um ticket por mensagem, na mesma ordem.
            var tickets = corpo?.Data ?? [];
            for (var i = 0; i < Math.Min(tickets.Count, lote.Length); i++)
            {
                if (tickets[i].Status != "error") continue;
                if (tickets[i].Details?.Error == "DeviceNotRegistered")
                    invalidos.Add(lote[i].To);
                else
                    logger.LogWarning("Expo não entregou o push para {Token}: {Erro} {Mensagem}",
                        lote[i].To, tickets[i].Details?.Error, tickets[i].Message);
            }
        }
        return invalidos;
    }

    private record RespostaEnvio(List<Ticket>? Data, List<ErroEnvio>? Errors);
    private record ErroEnvio(string? Code, string? Message);
    private record Ticket(string? Status, string? Message, DetalhesTicket? Details);
    private record DetalhesTicket(string? Error);
}
