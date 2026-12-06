using GpMarket.Api.Notificacoes;

namespace GpMarket.Api.Tests;

public class FilaNotificacoesTests
{
    [Fact]
    public void Enfileirar_entrega_o_aviso_ao_leitor()
    {
        var fila = new FilaNotificacoes();
        var aviso = new AvisoPedidoEncerramento(Guid.NewGuid(), Guid.NewGuid(), "João");

        fila.Enfileirar(aviso);

        Assert.True(fila.Leitor.TryRead(out var lido));
        Assert.Equal(aviso, lido);
    }
}
