using System.Threading.Channels;

namespace GpMarket.Api.Notificacoes;

/// <summary>
/// Fila em memória entre quem pede o aviso (a requisição do cliente) e quem envia
/// (<see cref="NotificacoesWorker"/>): o cliente não espera pela Expo.
/// Avisos na fila se perdem se a API reiniciar antes de enviar; para um aviso é aceitável.
/// </summary>
public interface IFilaNotificacoes
{
    /// <summary>Nunca bloqueia nem lança.</summary>
    void Enfileirar(AvisoPedidoEncerramento aviso);

    ChannelReader<AvisoPedidoEncerramento> Leitor { get; }
}

public class FilaNotificacoes : IFilaNotificacoes
{
    private readonly Channel<AvisoPedidoEncerramento> canal =
        Channel.CreateUnbounded<AvisoPedidoEncerramento>(new UnboundedChannelOptions { SingleReader = true });

    public void Enfileirar(AvisoPedidoEncerramento aviso) => canal.Writer.TryWrite(aviso);

    public ChannelReader<AvisoPedidoEncerramento> Leitor => canal.Reader;
}
