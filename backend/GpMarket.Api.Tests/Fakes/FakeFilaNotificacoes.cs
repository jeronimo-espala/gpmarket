using System.Threading.Channels;
using GpMarket.Api.Notificacoes;

namespace GpMarket.Api.Tests.Fakes;

public class FakeFilaNotificacoes : IFilaNotificacoes
{
    public List<AvisoPedidoEncerramento> Avisos { get; } = [];

    public void Enfileirar(AvisoPedidoEncerramento aviso) => Avisos.Add(aviso);

    public ChannelReader<AvisoPedidoEncerramento> Leitor => throw new NotSupportedException();
}
