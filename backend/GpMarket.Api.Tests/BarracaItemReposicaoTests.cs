using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

/// <summary>O dono repõe (ou retira) unidades de um item só para o dia de hoje.</summary>
public class BarracaItemReposicaoTests
{
    private readonly FakeBarracaItemRepository repo = new();
    // 15/12/2026 09:00 em Brasília.
    private readonly FakeTimeProvider relogio = new(new DateTimeOffset(2026, 12, 15, 12, 0, 0, TimeSpan.Zero));
    private BarracaItemService Service => new(repo, relogio);
    private readonly Guid barraca = Guid.NewGuid();
    private readonly Guid dono = Guid.NewGuid();
    private readonly BarracaItem cadeira;

    public BarracaItemReposicaoTests()
    {
        cadeira = new BarracaItem { Id = Guid.NewGuid(), BarracaId = barraca, Nome = "Cadeira", QuantidadeTotal = 30, Ativo = true };
        repo.Itens.Add(cadeira);
    }

    private Task<Resultado<BarracaItemResponse>> Repor(int? quantidade) =>
        Service.RegistrarReposicaoAsync(cadeira.Id, dono, new ReposicaoRequest(quantidade));

    [Fact]
    public async Task Repor_soma_no_dia()
    {
        var r = await Repor(10);

        Assert.True(r.Sucesso);
        Assert.Equal((30, 10), (r.Valor!.QuantidadeTotal, r.Valor.ReposicaoHoje));
        var linha = Assert.Single(repo.Reposicoes);
        Assert.Equal((cadeira.Id, 10, (Guid?)dono), (linha.BarracaItemId, linha.Quantidade, linha.CriadoPorId));
        Assert.Equal(new DateTime(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc), linha.CriadoEm);
    }

    [Fact]
    public async Task Duas_reposicoes_acumulam()
    {
        await Repor(10);
        var r = await Repor(5);

        Assert.Equal(15, r.Valor!.ReposicaoHoje);
    }

    [Theory]
    [InlineData(2, 59, 0)]  // 23:59 de 14/12 em Brasília: era ontem
    [InlineData(3, 1, 10)]  // 00:01 de 15/12 em Brasília: é hoje
    public async Task Reposicao_de_ontem_nao_conta(int hora, int minuto, int esperado)
    {
        repo.Reposicoes.Add(new BarracaItemReposicao
        {
            Id = Guid.NewGuid(), BarracaItemId = cadeira.Id, Quantidade = 10,
            CriadoEm = new DateTime(2026, 12, 15, hora, minuto, 0, DateTimeKind.Utc),
        });

        var lista = await Service.ListarAsync(barraca, false);

        Assert.Equal(esperado, Assert.Single(lista.Valor!).ReposicaoHoje);
    }

    [Fact]
    public async Task Retirar_dentro_do_estoque()
    {
        var r = await Repor(-2);

        Assert.True(r.Sucesso);
        Assert.Equal(-2, r.Valor!.ReposicaoHoje);
    }

    [Fact]
    public async Task Retirar_alem_do_estoque_e_recusado()
    {
        var r = await Repor(-31);

        Assert.Equal(TipoFalha.Conflito, r.Falha);
        Assert.Equal("Não dá para retirar 31: o estoque de hoje de Cadeira é 30.", r.Mensagem);
        Assert.Empty(repo.Reposicoes);
    }

    [Fact]
    public async Task Zero_e_recusado()
    {
        var r = await Repor(0);

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Empty(repo.Reposicoes);
    }

    [Fact]
    public async Task Item_inexistente()
    {
        var r = await Service.RegistrarReposicaoAsync(Guid.NewGuid(), dono, new ReposicaoRequest(5));

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
    }

    [Fact]
    public async Task Editar_total_mantem_reposicao_de_hoje()
    {
        await Repor(10);

        var r = await Service.AtualizarAsync(cadeira.Id, new BarracaItemRequest("Cadeira", 20));

        Assert.Equal((20, 10), (r.Valor!.QuantidadeTotal, r.Valor.ReposicaoHoje));
    }
}
