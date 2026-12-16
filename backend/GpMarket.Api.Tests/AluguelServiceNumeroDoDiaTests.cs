using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

/// <summary>"Cliente #07": o número do aluguel recomeça todo dia (Brasília), por barraca.</summary>
public class AluguelServiceNumeroDoDiaTests
{
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());
    private readonly Guid barraca = Guid.NewGuid();

    private async Task<AluguelResponse> Criar(Guid? barracaId = null)
    {
        var id = barracaId ?? barraca;
        var item = new BarracaItem { Id = Guid.NewGuid(), BarracaId = id, Nome = "Cadeira", QuantidadeTotal = 50, Ativo = true };
        var preco = new BarracaPreco
        {
            Id = Guid.NewGuid(), BarracaItemId = item.Id, BarracaItem = item,
            Modalidade = ModalidadeCobranca.Diaria, Valor = 10m, Ativo = true,
        };
        repo.Precos.Add(preco);
        var r = await Service.CriarAsync(id, Guid.NewGuid(),
            new CriarAluguelRequest(null, null, [new(preco.Id, 1, null)], false, "pix", null, false));
        return r.Valor!;
    }

    [Fact]
    public async Task Primeiro_do_dia_e_1_e_os_seguintes_somam()
    {
        Assert.Equal(1, (await Criar()).NumeroDoDia);
        Assert.Equal(2, (await Criar()).NumeroDoDia);
        Assert.Equal(3, (await Criar()).NumeroDoDia);
    }

    [Fact]
    public async Task Outra_barraca_tem_contagem_propria()
    {
        await Criar();
        await Criar();

        Assert.Equal(1, (await Criar(Guid.NewGuid())).NumeroDoDia);
    }

    [Fact]
    public async Task Conta_cancelados()
    {
        var primeiro = await Criar();
        repo.Alugueis.Single(a => a.Id == primeiro.Id).Status = StatusAluguel.Cancelado;

        Assert.Equal(2, (await Criar()).NumeroDoDia);
    }

    [Fact]
    public async Task Aluguel_de_ontem_nao_conta()
    {
        repo.Alugueis.Add(new Aluguel
        {
            Id = Guid.NewGuid(), BarracaId = barraca, Status = StatusAluguel.Finalizado, NumeroDoDia = 5,
            IniciadoEm = EstoqueDoDia.InicioDeHojeUtc(DateTime.UtcNow).AddMinutes(-10),
        });

        Assert.Equal(1, (await Criar()).NumeroDoDia);
    }

    [Fact]
    public void Inicio_do_dia_e_o_de_Brasilia() => Assert.Equal(
        new DateTime(2026, 12, 16, 3, 0, 0, DateTimeKind.Utc),
        EstoqueDoDia.InicioDeHojeUtc(new DateTime(2026, 12, 17, 2, 50, 0, DateTimeKind.Utc)));
}
