using GpMarket.Api.Repositories;

namespace GpMarket.Api.Notificacoes;

/// <summary>Monta e envia o push "Cliente pediu para encerrar" para os celulares da barraca.</summary>
public class NotificadorPedidoEncerramento(IDispositivoRepository dispositivos, ExpoPushClient expo)
{
    public const string Canal = "pedidos"; // o app cria este canal no Android

    public async Task NotificarAsync(AvisoPedidoEncerramento aviso, CancellationToken ct)
    {
        var tokens = await dispositivos.ListarTokensAsync(aviso.BarracaId);
        if (tokens.Count == 0) return;

        var quem = string.IsNullOrWhiteSpace(aviso.ClienteNome) ? "Um cliente" : aviso.ClienteNome.Trim();
        var data = new Dictionary<string, string> { ["aluguelId"] = aviso.AluguelId.ToString() };
        var mensagens = tokens
            .Select(t => new ExpoMensagem(t, "Cliente pediu para encerrar", $"{quem} quer encerrar o aluguel. Vá cobrar.", data, Canal))
            .ToList();

        var invalidos = await expo.EnviarAsync(mensagens, ct);
        await dispositivos.RemoverPorTokensAsync(invalidos);
    }
}
