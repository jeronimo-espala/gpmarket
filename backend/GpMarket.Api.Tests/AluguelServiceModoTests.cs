using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

/// <summary>O aluguel nasce com o modo da barraca e o guarda: trocar o modo depois não o afeta.</summary>
public class AluguelServiceModoTests
{
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());

    private Task<Resultado<AluguelResponse>> Criar(Guid? barracaId = null)
    {
        var id = barracaId ?? Guid.NewGuid();
        var item = new BarracaItem { Id = Guid.NewGuid(), BarracaId = id, Nome = "Cadeira", QuantidadeTotal = 50, Ativo = true };
        var preco = new BarracaPreco
        {
            Id = Guid.NewGuid(), BarracaItemId = item.Id, BarracaItem = item,
            Modalidade = ModalidadeCobranca.Diaria, Valor = 10m, Ativo = true,
        };
        repo.Precos.Add(preco);
        return Service.CriarAsync(id, Guid.NewGuid(),
            new CriarAluguelRequest(null, null, [new(preco.Id, 1, null)], false, "pix", null, false));
    }

    [Theory]
    [InlineData(ModoPraia.Lotada)]
    [InlineData(ModoPraia.Tranquila)]
    public async Task Criar_copia_o_modo_da_barraca(ModoPraia modo)
    {
        repo.ModoBarraca = modo;

        var r = await Criar();

        Assert.True(r.Sucesso);
        Assert.Equal(EnumTextos.ModoPraia[modo], r.Valor!.Modo);
        Assert.Equal(modo, repo.Alugueis.Single().Modo);
    }

    [Fact]
    public async Task Trocar_o_modo_da_barraca_nao_muda_aluguel_aberto()
    {
        repo.ModoBarraca = ModoPraia.Tranquila;
        await Criar();
        var aluguel = repo.Alugueis.Single();
        aluguel.Barraca = new Barraca { Id = aluguel.BarracaId, Nome = "Barraca", Praia = "Praia", Modo = ModoPraia.Lotada };

        var r = await Service.ObterPublicoAsync(aluguel.CodigoAcesso);

        Assert.True(r.Valor!.LocalizacaoAtiva);
    }

    [Fact]
    public async Task Criar_em_barraca_inexistente_da_nao_encontrado()
    {
        repo.ModoBarraca = null;

        var r = await Criar();

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
    }
}
