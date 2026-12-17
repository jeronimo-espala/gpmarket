using GpMarket.Api.Models;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

/// <summary>O dono escolhe o modo do dia da barraca (o acesso só do dono é coberto em AcessoBarracaTests).</summary>
public class BarracaServiceModoTests
{
    private readonly FakeBarracaRepository repo = new();
    private BarracaService Service => new(repo);

    private Barraca NovaBarraca()
    {
        var b = new Barraca
        {
            Id = Guid.NewGuid(), Nome = "Barraca", Praia = "Praia", Cidade = "Santos", Estado = "SP",
            DonoId = Guid.NewGuid(), AtualizadoEm = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc),
        };
        repo.Barracas.Add(b);
        return b;
    }

    [Theory]
    [InlineData("tranquila")]
    [InlineData("  Tranquila ")]
    public async Task TrocarModo_grava_e_devolve(string texto)
    {
        var b = NovaBarraca();

        var r = await Service.TrocarModoAsync(b.Id, texto, PapelNaBarraca.Dono);

        Assert.True(r.Sucesso);
        Assert.Equal("tranquila", r.Valor!.Modo);
        Assert.Equal(ModoPraia.Tranquila, b.Modo);
        Assert.True(b.AtualizadoEm > new DateTime(2020, 1, 1));
    }

    [Fact]
    public async Task TrocarModo_com_texto_invalido_da_invalido()
    {
        var b = NovaBarraca();

        var r = await Service.TrocarModoAsync(b.Id, "cheia", PapelNaBarraca.Dono);

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Equal("Modo inválido. Use lotada ou tranquila.", r.Mensagem);
        Assert.Equal(ModoPraia.Lotada, b.Modo);
    }

    [Fact]
    public async Task TrocarModo_em_barraca_inexistente_da_nao_encontrado()
    {
        var r = await Service.TrocarModoAsync(Guid.NewGuid(), "lotada", PapelNaBarraca.Dono);

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
    }
}
