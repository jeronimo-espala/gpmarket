using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Services.Painel;

namespace GpMarket.Api.Tests;

public class PainelCalculosTests
{
    // 15/12/2026 09:00 em Brasília (-03:00) = 12:00 UTC.
    private static readonly DateTime Nove = new(2026, 12, 15, 12, 0, 0, DateTimeKind.Utc);

    private static readonly BarracaItem GuardaSol = new() { Id = Guid.NewGuid(), Nome = "Guarda-sol", QuantidadeTotal = 20, Ativo = true };
    private static readonly BarracaItem Cadeira = new() { Id = Guid.NewGuid(), Nome = "Cadeira", QuantidadeTotal = 40, Ativo = true };

    private static AluguelItem Linha(BarracaItem item, int qtd, decimal unitario, decimal? tabela = null,
        ModalidadeCobranca modalidade = ModalidadeCobranca.Hora) => new()
    {
        Id = Guid.NewGuid(), BarracaItemId = item.Id, BarracaItem = item, Quantidade = qtd,
        Modalidade = modalidade, ValorUnitario = unitario, ValorTabela = tabela ?? unitario,
    };

    private static Aluguel Finalizado(DateTime inicio, DateTime fim, decimal cobrado, params AluguelItem[] itens) => new()
    {
        Id = Guid.NewGuid(), Status = StatusAluguel.Finalizado, IniciadoEm = inicio, FinalizadoEm = fim,
        ValorTotal = cobrado, Itens = itens.ToList(),
    };

    private static Aluguel Cancelado(DateTime inicio, DateTime fim, params AluguelItem[] itens) => new()
    {
        Id = Guid.NewGuid(), Status = StatusAluguel.Cancelado, IniciadoEm = inicio, FinalizadoEm = fim, Itens = itens.ToList(),
    };

    private static Aluguel Ativo(DateTime inicio, params AluguelItem[] itens) => new()
    {
        Id = Guid.NewGuid(), Status = StatusAluguel.Ativo, IniciadoEm = inicio, Itens = itens.ToList(),
    };

    private static Usuario Pessoa(string nome, PapelUsuario papel = PapelUsuario.Ajudante) =>
        new() { Id = Guid.NewGuid(), Nome = nome, Papel = papel };

    [Fact]
    public void ValorTabela_usa_preco_de_tabela()
    {
        var itens = new[] { Linha(GuardaSol, 1, unitario: 15, tabela: 20) };

        Assert.Equal(40m, CalculoAluguel.ValorTabela(itens, Nove, Nove.AddHours(2)));
        Assert.Equal(30m, CalculoAluguel.ValorTotal(itens, Nove, Nove.AddHours(2)));
    }

    [Fact]
    public void Desconto_contra_tabela() =>
        Assert.Equal(15m, PainelCalculos.Desconto(
            Finalizado(Nove, Nove.AddHours(2), 25, Linha(GuardaSol, 1, unitario: 15, tabela: 20))));

    [Fact]
    public void Desconto_nunca_negativo() =>
        Assert.Equal(0m, PainelCalculos.Desconto(
            Finalizado(Nove, Nove.AddHours(2), 50, Linha(GuardaSol, 1, unitario: 20))));

    [Fact]
    public void Desconto_para_no_pedido_de_encerramento()
    {
        var a = Finalizado(Nove, Nove.AddHours(3), 20, Linha(GuardaSol, 1, unitario: 20));
        a.EncerramentoSolicitadoEm = Nove.AddHours(1);

        Assert.Equal(0m, PainelCalculos.Desconto(a)); // tabela = 1h = 20, cobrado 20
    }

    [Fact]
    public void Desconto_de_cancelado_e_zero() =>
        Assert.Equal(0m, PainelCalculos.Desconto(Cancelado(Nove, Nove.AddHours(2), Linha(GuardaSol, 1, unitario: 20))));

    [Fact]
    public void Ratear_divide_pelo_peso_e_soma_exato()
    {
        var a = Finalizado(Nove, Nove.AddHours(1), 100, Linha(GuardaSol, 1, unitario: 10), Linha(Cadeira, 2, unitario: 10));

        var partes = PainelCalculos.Ratear(a);

        Assert.Equal([33.33m, 66.67m], partes.Select(p => p.Valor));
        Assert.Equal(100m, partes.Sum(p => p.Valor));
    }

    [Fact]
    public void Ratear_peso_zero_divide_igual()
    {
        var a = Finalizado(Nove, Nove.AddHours(1), 10, Linha(GuardaSol, 1, unitario: 0), Linha(Cadeira, 1, unitario: 0));

        Assert.Equal([5m, 5m], PainelCalculos.Ratear(a).Select(p => p.Valor));
    }

    [Fact]
    public void DiaLocal_23h30_de_Brasilia_e_o_mesmo_dia() =>
        Assert.Equal(new DateOnly(2026, 12, 15),
            FusoBarraca.DiaLocal(new DateTime(2026, 12, 16, 2, 30, 0, DateTimeKind.Utc)));

    [Fact]
    public void InicioDoDiaUtc_e_meia_noite_de_Brasilia() =>
        Assert.Equal(new DateTime(2026, 12, 15, 3, 0, 0, DateTimeKind.Utc),
            FusoBarraca.InicioDoDiaUtc(new DateOnly(2026, 12, 15)));

    [Fact]
    public void InicioDoDiaUtc_em_dia_que_comecou_o_horario_de_verao()
    {
        // 04/11/2018: o relógio pulou de 00:00 para 01:00 (-02:00); meia-noite não existiu.
        Assert.Equal(new DateTime(2018, 11, 4, 3, 0, 0, DateTimeKind.Utc),
            FusoBarraca.InicioDoDiaUtc(new DateOnly(2018, 11, 4)));
    }

    [Fact]
    public void Financeiro_porDia_inclui_dias_zerados()
    {
        var dia2 = new DateTime(2026, 12, 2, 15, 0, 0, DateTimeKind.Utc);
        var a = Finalizado(dia2, dia2.AddHours(1), 40, Linha(GuardaSol, 1, unitario: 40));

        var f = PainelCalculos.Financeiro([a], new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 3));

        Assert.Equal(
            [(new DateOnly(2026, 12, 1), 0m, 0), (new DateOnly(2026, 12, 2), 40m, 1), (new DateOnly(2026, 12, 3), 0m, 0)],
            f.PorDia.Select(d => (d.Data, d.Recebido, d.Alugueis)));
    }

    [Fact]
    public void Financeiro_aluguel_23h30_entra_no_dia_local()
    {
        var fim = new DateTime(2026, 12, 3, 2, 30, 0, DateTimeKind.Utc); // 02/12 23:30 em Brasília
        var a = Finalizado(fim.AddHours(-1), fim, 40, Linha(GuardaSol, 1, unitario: 40));

        var f = PainelCalculos.Financeiro([a], new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 3));

        Assert.Equal(40m, f.PorDia.Single(d => d.Data == new DateOnly(2026, 12, 2)).Recebido);
    }

    [Fact]
    public void Financeiro_vazio_nao_divide_por_zero()
    {
        var f = PainelCalculos.Financeiro([], new DateOnly(2026, 11, 16), new DateOnly(2026, 12, 15));

        Assert.Equal(new FinanceiroTotalEsperado(0, 0, 0, 0, 0), Esperado(f.Total));
        Assert.Equal(30, f.PorDia.Count);
        Assert.All(f.PorDia, d => Assert.Equal(0m, d.Recebido));
        Assert.Empty(f.PorItem);
        Assert.Empty(f.PorAjudante);
    }

    private record FinanceiroTotalEsperado(decimal Recebido, int Alugueis, int Cancelados, decimal TicketMedio, decimal Descontos);
    private static FinanceiroTotalEsperado Esperado(Dtos.FinanceiroTotal t) =>
        new(t.Recebido, t.Alugueis, t.Cancelados, t.TicketMedio, t.Descontos);

    [Fact]
    public void Financeiro_cancelado_nao_soma()
    {
        var f = PainelCalculos.Financeiro(
            [Finalizado(Nove, Nove.AddHours(1), 50, Linha(GuardaSol, 1, unitario: 50)), Cancelado(Nove, Nove.AddHours(1), Linha(GuardaSol, 1, unitario: 50))],
            new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 15));

        Assert.Equal(new FinanceiroTotalEsperado(50, 1, 1, 50, 0), Esperado(f.Total));
    }

    [Fact]
    public void Financeiro_ticket_e_descontos()
    {
        var f = PainelCalculos.Financeiro(
            [
                Finalizado(Nove, Nove.AddHours(2), 25, Linha(GuardaSol, 1, unitario: 15, tabela: 20)), // desconto 15
                Finalizado(Nove, Nove.AddHours(1), 20, Linha(GuardaSol, 1, unitario: 20)),            // desconto 0
            ],
            new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 15));

        Assert.Equal(new FinanceiroTotalEsperado(45, 2, 0, 22.5m, 15), Esperado(f.Total));
    }

    [Fact]
    public void Financeiro_por_item_e_modalidade_usam_rateio()
    {
        var a = Finalizado(Nove, Nove.AddHours(1), 100,
            Linha(GuardaSol, 1, unitario: 10), Linha(Cadeira, 2, unitario: 10, modalidade: ModalidadeCobranca.Diaria));

        var f = PainelCalculos.Financeiro([a], new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 15));

        Assert.Equal([("Cadeira", 2, 66.67m), ("Guarda-sol", 1, 33.33m)], f.PorItem.Select(i => (i.Nome, i.Unidades, i.Recebido)));
        Assert.Equal([("diaria", 66.67m), ("hora", 33.33m)], f.PorModalidade.Select(m => (m.Modalidade, m.Recebido)));
    }

    [Fact]
    public void PorAjudante_separa_alugou_e_recebeu()
    {
        Usuario ana = Pessoa("Ana"), bruno = Pessoa("Bruno");
        var a = Finalizado(Nove, Nove.AddHours(1), 40, Linha(GuardaSol, 1, unitario: 40));
        (a.CriadoPor, a.CriadoPorId, a.EncerradoPor, a.EncerradoPorId) = (ana, ana.Id, bruno, bruno.Id);
        var c = Cancelado(Nove, Nove.AddHours(1), Linha(GuardaSol, 1, unitario: 40));
        (c.CriadoPor, c.CriadoPorId, c.EncerradoPor, c.EncerradoPorId) = (ana, ana.Id, ana, ana.Id);

        var f = PainelCalculos.Financeiro([a, c], new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 15));

        Assert.Equal(
            [(bruno.Id, "Bruno", "ajudante", 0, 40m, 0), (ana.Id, "Ana", "ajudante", 2, 0m, 1)],
            f.PorAjudante.Select(p => ((Guid)p.UsuarioId!, p.Nome, p.Papel, p.Alugou, p.Recebeu, p.Cancelou)));
    }

    [Fact]
    public void PorAjudante_sem_registro_vai_por_ultimo()
    {
        var dono = Pessoa("Zé", PapelUsuario.Dono);
        var antigo = Finalizado(Nove, Nove.AddHours(1), 100, Linha(GuardaSol, 1, unitario: 100));
        var novo = Finalizado(Nove, Nove.AddHours(1), 10, Linha(GuardaSol, 1, unitario: 10));
        (novo.CriadoPor, novo.CriadoPorId, novo.EncerradoPor, novo.EncerradoPorId) = (dono, dono.Id, dono, dono.Id);

        var f = PainelCalculos.Financeiro([antigo, novo], new DateOnly(2026, 12, 15), new DateOnly(2026, 12, 15));

        Assert.Equal("Zé", f.PorAjudante[0].Nome);
        Assert.Equal("dono", f.PorAjudante[0].Papel);
        var ultimo = f.PorAjudante[^1];
        Assert.Equal((null, "Não registrado", null, 1, 100m, 0),
            (ultimo.UsuarioId, ultimo.Nome, ultimo.Papel, ultimo.Alugou, ultimo.Recebeu, ultimo.Cancelou));
    }

    [Fact]
    public void Hoje_ordena_pedido_de_encerramento_primeiro()
    {
        var antigo = Ativo(Nove, Linha(GuardaSol, 1, unitario: 20));
        var pediu = Ativo(Nove.AddHours(1), Linha(GuardaSol, 1, unitario: 20));
        pediu.EncerramentoSolicitadoEm = Nove.AddHours(2);
        var novo = Ativo(Nove.AddMinutes(30), Linha(GuardaSol, 1, unitario: 20));

        var h = PainelCalculos.Hoje([antigo, pediu, novo], [], [GuardaSol], Sem, Nove.AddHours(3));

        Assert.Equal([pediu.Id, antigo.Id, novo.Id], h.NaRua.Select(n => n.Id));
    }

    private static readonly Dictionary<Guid, int> Sem = [];

    [Fact]
    public void Hoje_ocupacao_soma_reposicao()
    {
        var h = PainelCalculos.Hoje(
            [Ativo(Nove, Linha(Cadeira, 3, unitario: 10))],
            [], [Cadeira], new Dictionary<Guid, int> { [Cadeira.Id] = 10 }, Nove.AddHours(1));

        Assert.Equal([("Cadeira", 3, 50)], h.Resumo.UnidadesNaRua.Select(o => (o.Nome, o.Alugadas, o.Total)));
    }

    [Fact]
    public void Hoje_ocupacao_por_item()
    {
        var h = PainelCalculos.Hoje(
            [Ativo(Nove, Linha(GuardaSol, 3, unitario: 20)), Ativo(Nove, Linha(GuardaSol, 2, unitario: 20))],
            [], [GuardaSol, Cadeira], Sem, Nove.AddHours(1));

        Assert.Equal([("Cadeira", 0, 40), ("Guarda-sol", 5, 20)],
            h.Resumo.UnidadesNaRua.Select(o => (o.Nome, o.Alugadas, o.Total)));
    }

    [Fact]
    public void Hoje_resumo_e_valores_ate_agora()
    {
        var ativo = Ativo(Nove, Linha(GuardaSol, 1, unitario: 20)); // 1h10 → 2 horas = 40
        var fin = Finalizado(Nove, Nove.AddHours(1), 18, Linha(GuardaSol, 1, unitario: 20));
        var can = Cancelado(Nove, Nove.AddMinutes(5), Linha(GuardaSol, 1, unitario: 20));

        var h = PainelCalculos.Hoje([ativo], [can, fin], [GuardaSol], Sem, Nove.AddMinutes(70));

        Assert.Equal((18m, 1, 1, 1, 40m), (h.Resumo.RecebidoHoje, h.Resumo.FinalizadosHoje, h.Resumo.CanceladosHoje, h.Resumo.NaRua, h.Resumo.EmAndamento));
        Assert.Equal(40m, h.NaRua.Single().ValorAteAgora);
        Assert.Equal([fin.Id, can.Id], h.EncerradosHoje.Select(e => e.Id)); // mais recente primeiro
        var e = h.EncerradosHoje[0];
        Assert.Equal((18m, 20m, 20m, 2m), (e.ValorTotal, e.ValorCalculado, e.ValorTabela, e.Desconto));
        var c = h.EncerradosHoje[1];
        Assert.Equal((null, null, null, 0m), (c.ValorTotal, c.ValorCalculado, c.ValorTabela, c.Desconto));
    }
}
