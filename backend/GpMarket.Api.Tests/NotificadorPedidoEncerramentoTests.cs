using System.Net;
using System.Text.Json;
using GpMarket.Api.Notificacoes;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class NotificadorPedidoEncerramentoTests
{
    private readonly FakeDispositivoRepository repo = new();
    private readonly ListaLogger<ExpoPushClient> log = new();

    private NotificadorPedidoEncerramento Notificador(FakeHttpHandler http) =>
        new(repo, new ExpoPushClient(new HttpClient(http) { BaseAddress = new Uri("https://exp.host") }, log));

    private static JsonElement Mensagens(string corpo) => JsonDocument.Parse(corpo).RootElement;

    [Fact]
    public async Task Notificar_envia_titulo_corpo_e_data_para_todos_os_tokens()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]", "ExponentPushToken[b]");
        var aluguel = Guid.NewGuid();
        var http = FakeHttpHandler.TudoOk();

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, aluguel, "João"), default);

        var msgs = Mensagens(Assert.Single(http.Corpos));
        Assert.Equal(2, msgs.GetArrayLength());
        Assert.Equal(["ExponentPushToken[a]", "ExponentPushToken[b]"], msgs.EnumerateArray().Select(m => m.GetProperty("to").GetString()));
        var m = msgs[0];
        Assert.Equal("Cliente pediu para encerrar", m.GetProperty("title").GetString());
        Assert.Equal("João quer encerrar o aluguel. Vá cobrar.", m.GetProperty("body").GetString());
        Assert.Equal(aluguel.ToString(), m.GetProperty("data").GetProperty("aluguelId").GetString());
        Assert.Equal("pedidos", m.GetProperty("channelId").GetString());
        Assert.Equal("high", m.GetProperty("priority").GetString());
        Assert.Equal("default", m.GetProperty("sound").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task Notificar_sem_nome_usa_texto_generico(string? nome)
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]");
        var http = FakeHttpHandler.TudoOk();

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), nome), default);

        Assert.Equal("Um cliente quer encerrar o aluguel. Vá cobrar.",
            Mensagens(Assert.Single(http.Corpos))[0].GetProperty("body").GetString());
    }

    [Fact]
    public async Task Notificar_barraca_sem_tokens_nao_chama_a_Expo()
    {
        var barraca = repo.NovaBarraca();
        var http = FakeHttpHandler.TudoOk();

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        Assert.Empty(http.Corpos);
    }

    [Fact]
    public async Task Notificar_remove_token_DeviceNotRegistered()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[vale]", "ExponentPushToken[morto]");
        var http = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(HttpStatusCode.OK, """
            {"data":[{"status":"ok","id":"x"},{"status":"error","message":"m","details":{"error":"DeviceNotRegistered"}}]}
            """));

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        Assert.Equal(["ExponentPushToken[vale]"], await repo.ListarTokensAsync(barraca));
    }

    [Fact]
    public async Task Notificar_com_outro_erro_da_Expo_nao_remove_o_token()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]");
        var http = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(HttpStatusCode.OK, """
            {"data":[{"status":"error","message":"m","details":{"error":"MessageRateExceeded"}}]}
            """));

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        Assert.Single(await repo.ListarTokensAsync(barraca));
    }

    [Fact]
    public async Task Notificar_com_Expo_fora_do_ar_lanca_e_nao_remove_tokens()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]");
        var http = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(HttpStatusCode.InternalServerError, "{}"));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default));

        Assert.Single(await repo.ListarTokensAsync(barraca));
    }

    [Fact]
    public async Task Notificar_mais_de_100_tokens_envia_em_lotes()
    {
        var barraca = repo.NovaBarraca(Enumerable.Range(0, 150).Select(i => $"ExponentPushToken[{i}]").ToArray());
        var http = FakeHttpHandler.TudoOk();

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        Assert.Equal([100, 50], http.Corpos.Select(c => Mensagens(c).GetArrayLength()));
    }

    [Fact]
    public async Task Notificar_com_erro_da_Expo_na_mensagem_registra_aviso_no_log()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]");
        var http = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(HttpStatusCode.OK, """
            {"data":[{"status":"error","message":"Unable to retrieve the FCM server key","details":{"error":"InvalidCredentials"}}]}
            """));

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        var (nivel, mensagem) = Assert.Single(log.Entradas);
        Assert.Equal(Microsoft.Extensions.Logging.LogLevel.Warning, nivel);
        Assert.Contains("InvalidCredentials", mensagem);
        Assert.Contains("Unable to retrieve the FCM server key", mensagem);
    }

    [Fact]
    public async Task Notificar_com_erro_geral_da_Expo_registra_aviso_no_log()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]");
        var http = new FakeHttpHandler((_, _) => FakeHttpHandler.Json(HttpStatusCode.OK, """
            {"data":[],"errors":[{"code":"PUSH_TOO_MANY_EXPERIENCE_IDS","message":"varios projetos"}]}
            """));

        await Notificador(http).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        Assert.Contains(log.Entradas, e => e.Mensagem.Contains("PUSH_TOO_MANY_EXPERIENCE_IDS"));
    }

    [Fact]
    public async Task Notificar_tudo_ok_nao_registra_aviso()
    {
        var barraca = repo.NovaBarraca("ExponentPushToken[a]");

        await Notificador(FakeHttpHandler.TudoOk()).NotificarAsync(new AvisoPedidoEncerramento(barraca, Guid.NewGuid(), "João"), default);

        Assert.Empty(log.Entradas);
    }
}
