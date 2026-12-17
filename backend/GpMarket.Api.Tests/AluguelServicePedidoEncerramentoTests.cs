using GpMarket.Api.Models;
using GpMarket.Api.Notificacoes;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

public class AluguelServicePedidoEncerramentoTests
{
    private const string Codigo = "ABCDEFGHJK"; // formato válido: 10 caracteres do alfabeto do código
    private readonly FakeAluguelRepository repo = new();
    private readonly FakeFilaNotificacoes fila = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), fila);

    private Aluguel NovoAluguel(StatusAluguel status = StatusAluguel.Ativo, ModoPraia modo = ModoPraia.Tranquila)
    {
        var a = new Aluguel
        {
            Id = Guid.NewGuid(), BarracaId = Guid.NewGuid(), CodigoAcesso = Codigo, ClienteNome = "João",
            Status = status, IniciadoEm = DateTime.UtcNow.AddHours(-1), Modo = modo,
        };
        repo.Alugueis.Add(a);
        return a;
    }

    [Fact]
    public async Task Primeiro_pedido_enfileira_aviso_com_barraca_aluguel_e_nome()
    {
        var a = NovoAluguel();

        var r = await Service.PedirEncerramentoAsync(Codigo);

        Assert.True(r.Sucesso);
        Assert.Equal(new AvisoPedidoEncerramento(a.BarracaId, a.Id, "João"), Assert.Single(fila.Avisos));
    }

    [Fact]
    public async Task Pedido_repetido_nao_enfileira_de_novo()
    {
        NovoAluguel();

        await Service.PedirEncerramentoAsync(Codigo);
        await Service.PedirEncerramentoAsync(Codigo);

        Assert.Single(fila.Avisos);
    }

    [Fact]
    public async Task Pedir_desfazer_e_pedir_de_novo_enfileira_duas_vezes()
    {
        NovoAluguel();

        await Service.PedirEncerramentoAsync(Codigo);
        await Service.DesfazerPedidoEncerramentoAsync(Codigo);
        await Service.PedirEncerramentoAsync(Codigo);

        Assert.Equal(2, fila.Avisos.Count);
    }

    [Fact]
    public async Task Codigo_de_aluguel_finalizado_nao_enfileira()
    {
        NovoAluguel(StatusAluguel.Finalizado);

        var r = await Service.PedirEncerramentoAsync(Codigo);

        Assert.False(r.Sucesso);
        Assert.Empty(fila.Avisos);
    }

    [Fact]
    public async Task PedirEncerramento_em_aluguel_lotado_da_conflito()
    {
        var a = NovoAluguel(modo: ModoPraia.Lotada);

        var r = await Service.PedirEncerramentoAsync(Codigo);

        Assert.Equal(TipoFalha.Conflito, r.Falha);
        Assert.Equal("Este aluguel não usa a página do cliente.", r.Mensagem);
        Assert.Null(a.EncerramentoSolicitadoEm);
        Assert.Empty(fila.Avisos);
    }
}
