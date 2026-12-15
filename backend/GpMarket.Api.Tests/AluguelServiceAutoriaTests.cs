using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

/// <summary>O aluguel guarda quem o criou e quem o encerrou (finalizou ou cancelou).</summary>
public class AluguelServiceAutoriaTests
{
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());
    private readonly Guid barraca = Guid.NewGuid();
    private readonly Guid ana = Guid.NewGuid(), bruno = Guid.NewGuid(), carla = Guid.NewGuid();

    private BarracaPreco NovoPreco()
    {
        var item = new BarracaItem { Id = Guid.NewGuid(), BarracaId = barraca, Nome = "Guarda-sol", QuantidadeTotal = 10, Ativo = true };
        var preco = new BarracaPreco
        {
            Id = Guid.NewGuid(), BarracaItemId = item.Id, BarracaItem = item,
            Modalidade = ModalidadeCobranca.Hora, Valor = 20m, Ativo = true,
        };
        repo.Precos.Add(preco);
        return preco;
    }

    private async Task<Aluguel> CriarPor(Guid usuario)
    {
        var preco = NovoPreco();
        var r = await Service.CriarAsync(barraca, usuario, new CriarAluguelRequest(null, null, [new(preco.Id, 1, null)]));
        Assert.True(r.Sucesso);
        return repo.Alugueis.Single(a => a.Id == r.Valor!.Id);
    }

    [Fact]
    public async Task Criar_grava_quem_criou()
    {
        var a = await CriarPor(ana);

        Assert.Equal(ana, a.CriadoPorId);
        Assert.Null(a.EncerradoPorId);
    }

    [Fact]
    public async Task Finalizar_grava_quem_encerrou()
    {
        var a = await CriarPor(ana);

        var r = await Service.FinalizarAsync(a.Id, bruno, new FinalizarAluguelRequest(null));

        Assert.True(r.Sucesso);
        Assert.Equal(ana, a.CriadoPorId);
        Assert.Equal(bruno, a.EncerradoPorId);
    }

    [Fact]
    public async Task Cancelar_grava_quem_encerrou()
    {
        var a = await CriarPor(ana);

        var r = await Service.CancelarAsync(a.Id, bruno);

        Assert.True(r.Sucesso);
        Assert.Equal(StatusAluguel.Cancelado, a.Status);
        Assert.Equal(bruno, a.EncerradoPorId);
    }

    [Fact]
    public async Task Finalizar_aluguel_ja_encerrado_nao_muda_quem_encerrou()
    {
        var a = await CriarPor(ana);
        await Service.FinalizarAsync(a.Id, bruno, new FinalizarAluguelRequest(null));

        var r = await Service.FinalizarAsync(a.Id, carla, new FinalizarAluguelRequest(null));

        Assert.False(r.Sucesso);
        Assert.Equal(TipoFalha.Conflito, r.Falha);
        Assert.Equal(bruno, a.EncerradoPorId);
    }
}
