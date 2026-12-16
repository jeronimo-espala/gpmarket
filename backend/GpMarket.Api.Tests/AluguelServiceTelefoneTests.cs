using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

/// <summary>O dono digita o celular do cliente na tela do Pix para mandar pelo WhatsApp.</summary>
public class AluguelServiceTelefoneTests
{
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());

    private Aluguel NovoAluguel(string? telefone = null)
    {
        var a = new Aluguel
        {
            Id = Guid.NewGuid(), BarracaId = Guid.NewGuid(), CodigoAcesso = "ABCDEFGHJK",
            Status = StatusAluguel.Ativo, IniciadoEm = DateTime.UtcNow, ClienteTelefone = telefone,
        };
        repo.Alugueis.Add(a);
        return a;
    }

    [Fact]
    public async Task TrocarTelefone_grava_o_numero()
    {
        var a = NovoAluguel();

        var r = await Service.TrocarTelefoneClienteAsync(a.Id, new ClienteTelefoneRequest(" (21) 99999-0000 "));

        Assert.True(r.Sucesso);
        Assert.Equal("(21) 99999-0000", a.ClienteTelefone);
        Assert.Equal("(21) 99999-0000", r.Valor!.ClienteTelefone);
    }

    [Fact]
    public async Task TrocarTelefone_vazio_apaga()
    {
        var a = NovoAluguel("(21) 99999-0000");

        await Service.TrocarTelefoneClienteAsync(a.Id, new ClienteTelefoneRequest("  "));

        Assert.Null(a.ClienteTelefone);
    }

    [Fact]
    public async Task TrocarTelefone_de_aluguel_inexistente_nao_encontra()
    {
        var r = await Service.TrocarTelefoneClienteAsync(Guid.NewGuid(), new ClienteTelefoneRequest("21999990000"));

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
    }
}
