using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

/// <summary>O disponível e os avisos do aluguel contam a reposição de hoje.</summary>
public class AluguelServiceReposicaoTests
{
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());
    private readonly Guid barraca = Guid.NewGuid();
    private readonly BarracaItem guardaSol;
    private readonly BarracaPreco preco;

    public AluguelServiceReposicaoTests()
    {
        guardaSol = new BarracaItem { Id = Guid.NewGuid(), BarracaId = barraca, Nome = "Guarda-sol", QuantidadeTotal = 10, Ativo = true };
        preco = new BarracaPreco
        {
            Id = Guid.NewGuid(), BarracaItemId = guardaSol.Id, BarracaItem = guardaSol,
            Modalidade = ModalidadeCobranca.Hora, Valor = 20m, Ativo = true,
        };
        guardaSol.Precos.Add(preco);
        repo.ItensAtivos.Add(guardaSol);
        repo.Precos.Add(preco);
        repo.Reposicoes[guardaSol.Id] = 5;
    }

    [Fact]
    public async Task Disponibilidade_soma_reposicao_de_hoje()
    {
        var r = await Service.DisponibilidadeAsync(barraca);

        var item = Assert.Single(r.Valor!);
        Assert.Equal((10, 5, 15), (item.QuantidadeTotal, item.ReposicaoHoje, item.QuantidadeDisponivel));
    }

    [Fact]
    public async Task Criar_sem_aviso_quando_reposicao_cobre()
    {
        var r = await Service.CriarAsync(barraca, Guid.NewGuid(), new CriarAluguelRequest(null, null, [new(preco.Id, 12, null)]));

        Assert.True(r.Sucesso);
        Assert.Empty(r.Valor!.Avisos);
    }

    [Fact]
    public async Task Criar_avisa_alem_do_estoque_do_dia()
    {
        var r = await Service.CriarAsync(barraca, Guid.NewGuid(), new CriarAluguelRequest(null, null, [new(preco.Id, 16, null)]));

        Assert.Contains("Guarda-sol: pediu 16, disponíveis 15.", r.Valor!.Avisos);
    }
}
