using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

public class AluguelServiceLocalizacaoTests
{
    private const string Codigo = "ABCDEFGHJK";
    private readonly FakeAluguelRepository repo = new();
    private readonly FakeFilaNotificacoes fila = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), fila);

    private Aluguel NovoAluguel(bool localizacao)
    {
        var barraca = new Barraca { Id = Guid.NewGuid(), Nome = "Barraca", Praia = "Praia" };
        var a = new Aluguel
        {
            Id = Guid.NewGuid(), BarracaId = barraca.Id, Barraca = barraca, CodigoAcesso = Codigo,
            Status = StatusAluguel.Ativo, IniciadoEm = DateTime.UtcNow.AddHours(-1),
            Modo = localizacao ? ModoPraia.Tranquila : ModoPraia.Lotada,
        };
        repo.Alugueis.Add(a);
        return a;
    }

    private static LocalizacaoRequest Local() => new(-23.96, -46.33, 8);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ObterPublico_informa_localizacao_ativa(bool ligada)
    {
        NovoAluguel(ligada);

        var r = await Service.ObterPublicoAsync(Codigo);

        Assert.Equal(ligada, r.Valor!.LocalizacaoAtiva);
    }

    [Fact]
    public async Task RegistrarLocalizacao_com_localizacao_desligada_da_conflito()
    {
        var a = NovoAluguel(false);

        var r = await Service.RegistrarLocalizacaoAsync(Codigo, Local());

        Assert.Equal(TipoFalha.Conflito, r.Falha);
        Assert.Equal("Este aluguel não usa a localização do cliente.", r.Mensagem);
        Assert.Null(a.Latitude);
    }

    [Fact]
    public async Task RegistrarLocalizacao_com_localizacao_ligada_grava()
    {
        var a = NovoAluguel(true);

        var r = await Service.RegistrarLocalizacaoAsync(Codigo, Local());

        Assert.True(r.Sucesso);
        Assert.Equal(-23.96, a.Latitude);
    }
}
