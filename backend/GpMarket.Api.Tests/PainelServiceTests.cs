using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Services.Painel;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class PainelServiceTests
{
    private readonly FakePainelRepository repo = new();
    // 15/12/2026 12:00 em Brasília.
    private readonly FakeTimeProvider relogio = new(new DateTimeOffset(2026, 12, 15, 15, 0, 0, TimeSpan.Zero));
    private PainelService Service => new(repo, relogio);
    private readonly Guid barraca = Guid.NewGuid();

    private static readonly DateTime InicioDia15 = new(2026, 12, 15, 3, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime InicioDia16 = new(2026, 12, 16, 3, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Financeiro_sem_datas_usa_ultimos_30_dias()
    {
        var r = await Service.FinanceiroAsync(barraca, null, null);

        Assert.True(r.Sucesso);
        Assert.Equal((new DateOnly(2026, 11, 16), new DateOnly(2026, 12, 15)), (r.Valor!.De, r.Valor.Ate));
    }

    [Fact]
    public async Task Financeiro_so_de_vai_ate_hoje()
    {
        var r = await Service.FinanceiroAsync(barraca, new DateOnly(2026, 12, 1), null);

        Assert.Equal((new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 15)), (r.Valor!.De, r.Valor.Ate));
    }

    [Fact]
    public async Task Financeiro_so_ate_pega_30_dias_antes()
    {
        var r = await Service.FinanceiroAsync(barraca, null, new DateOnly(2026, 12, 10));

        Assert.Equal((new DateOnly(2026, 11, 11), new DateOnly(2026, 12, 10)), (r.Valor!.De, r.Valor.Ate));
    }

    [Fact]
    public async Task Financeiro_consulta_intervalo_utc_do_dia_local()
    {
        var dia = new DateOnly(2026, 12, 15);

        await Service.FinanceiroAsync(barraca, dia, dia);

        Assert.Equal((InicioDia15, InicioDia16), repo.UltimoIntervalo);
    }

    [Fact]
    public async Task Financeiro_de_depois_de_ate_da_400()
    {
        var r = await Service.FinanceiroAsync(barraca, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 1));

        Assert.Equal((TipoFalha.Invalido, "A data inicial é depois da final."), (r.Falha, r.Mensagem));
    }

    [Fact]
    public async Task Financeiro_mais_de_366_dias_da_400()
    {
        var r = await Service.FinanceiroAsync(barraca, new DateOnly(2025, 1, 1), new DateOnly(2026, 1, 2));

        Assert.Equal((TipoFalha.Invalido, "Escolha um período de até 366 dias."), (r.Falha, r.Mensagem));
    }

    [Fact]
    public async Task Financeiro_366_dias_passa()
    {
        var r = await Service.FinanceiroAsync(barraca, new DateOnly(2025, 1, 1), new DateOnly(2026, 1, 1));

        Assert.True(r.Sucesso);
    }

    [Fact]
    public async Task Financeiro_mes_com_inicio_de_horario_de_verao_nao_quebra()
    {
        var r = await Service.FinanceiroAsync(barraca, new DateOnly(2018, 11, 1), new DateOnly(2018, 11, 30));

        Assert.True(r.Sucesso);
    }

    [Theory]
    [InlineData(1999, 12, 31, 2000, 1, 5)]
    [InlineData(9999, 12, 1, 9999, 12, 31)]
    [InlineData(1, 1, 1, 1, 1, 2)]
    public async Task Financeiro_datas_fora_do_razoavel_dao_400(int a1, int m1, int d1, int a2, int m2, int d2)
    {
        var r = await Service.FinanceiroAsync(barraca, new DateOnly(a1, m1, d1), new DateOnly(a2, m2, d2));

        Assert.Equal((TipoFalha.Invalido, "Escolha datas entre 2000 e o ano que vem."), (r.Falha, r.Mensagem));
    }

    [Fact]
    public async Task Financeiro_so_ate_no_minimo_nao_quebra()
    {
        var r = await Service.FinanceiroAsync(barraca, null, DateOnly.MinValue);

        Assert.Equal(TipoFalha.Invalido, r.Falha);
    }

    [Fact]
    public async Task Hoje_busca_encerrados_do_dia_local()
    {
        var ontemTarde = new Aluguel
        {
            Id = Guid.NewGuid(), BarracaId = barraca, Status = StatusAluguel.Finalizado, ValorTotal = 99,
            IniciadoEm = InicioDia15.AddHours(-2), FinalizadoEm = InicioDia15.AddMinutes(-1),
        };
        repo.Alugueis.Add(ontemTarde);

        var h = await Service.HojeAsync(barraca);

        Assert.Equal((InicioDia15, InicioDia16), repo.UltimoIntervalo);
        Assert.Equal(0m, h.Resumo.RecebidoHoje);
        Assert.Equal(relogio.GetUtcNow().UtcDateTime, h.AtualizadoEm);
    }

    [Fact]
    public async Task Hoje_conta_reposicoes_desde_o_inicio_do_dia_local()
    {
        var cadeira = new BarracaItem { Id = Guid.NewGuid(), BarracaId = barraca, Nome = "Cadeira", QuantidadeTotal = 40, Ativo = true };
        repo.Itens.Add(cadeira);
        repo.Reposicoes[cadeira.Id] = 10;

        var h = await Service.HojeAsync(barraca);

        Assert.Equal(InicioDia15, repo.UltimoDesdeReposicoes);
        Assert.Equal(50, Assert.Single(h.Resumo.UnidadesNaRua).Total);
    }

    [Fact]
    public async Task Csv_nome_do_arquivo_tem_o_periodo()
    {
        var r = await Service.FinanceiroCsvAsync(barraca, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 15));

        Assert.Equal("financeiro-2026-12-01-a-2026-12-15.csv", r.Valor.NomeArquivo);
    }

    [Fact]
    public async Task Csv_periodo_invalido_da_400()
    {
        var r = await Service.FinanceiroCsvAsync(barraca, new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 1));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
    }

    [Fact]
    public async Task Barracas_so_as_do_dono()
    {
        var dono = Guid.NewGuid();
        repo.Barracas.Add(new Barraca { Id = Guid.NewGuid(), Nome = "Minha", Praia = "P", Cidade = "C", DonoId = dono });
        repo.Barracas.Add(new Barraca { Id = Guid.NewGuid(), Nome = "Alheia", DonoId = Guid.NewGuid() });

        var lista = await Service.BarracasAsync(dono);

        Assert.Equal(["Minha"], lista.Select(b => b.Nome));
    }
}
