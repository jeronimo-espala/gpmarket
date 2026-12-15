using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;

namespace GpMarket.Api.Services.Painel;

/// <summary>
/// Contas do painel do dono, sem banco nem relógio: recebem os aluguéis já carregados.
/// O dinheiro conta no dia (de Brasília) em que o aluguel foi finalizado; cancelado não soma.
/// </summary>
public static class PainelCalculos
{
    public const string NaoRegistrado = "Não registrado";

    /// <summary>Valor de tabela até o fim da cobrança (o pedido do cliente, se houve).</summary>
    public static decimal ValorTabela(Aluguel a, DateTime agoraUtc) =>
        CalculoAluguel.ValorTabela(a.Itens, a.IniciadoEm, a.FimDaCobranca(agoraUtc));

    public static decimal ValorCalculado(Aluguel a, DateTime agoraUtc) =>
        CalculoAluguel.ValorTotal(a.Itens, a.IniciadoEm, a.FimDaCobranca(agoraUtc));

    /// <summary>Quanto ficou abaixo da tabela. Só finalizado; nunca negativo.</summary>
    public static decimal Desconto(Aluguel a)
    {
        if (a.Status != StatusAluguel.Finalizado || a.ValorTotal is not { } cobrado) return 0m;
        return Math.Max(0m, ValorTabela(a, a.FinalizadoEm!.Value) - cobrado);
    }

    /// <summary>
    /// Divide o valor cobrado entre as linhas pelo peso valor_unitario × quantidade, em centavos;
    /// a sobra do arredondamento vai para a última linha. Peso total zero: partes iguais.
    /// </summary>
    public static List<(AluguelItem Item, decimal Valor)> Ratear(Aluguel a)
    {
        var total = a.ValorTotal ?? 0m;
        var itens = a.Itens;
        if (itens.Count == 0) return [];

        var pesos = itens.Select(i => i.ValorUnitario * i.Quantidade).ToList();
        var somaPesos = pesos.Sum();
        var partes = new List<(AluguelItem, decimal)>(itens.Count);
        var distribuido = 0m;
        for (var k = 0; k < itens.Count; k++)
        {
            decimal valor;
            if (k == itens.Count - 1) valor = total - distribuido;
            else
            {
                var fracao = somaPesos == 0 ? 1m / itens.Count : pesos[k] / somaPesos;
                valor = Math.Round(total * fracao, 2, MidpointRounding.AwayFromZero);
            }
            distribuido += valor;
            partes.Add((itens[k], valor));
        }
        return partes;
    }

    public static FinanceiroResponse Financeiro(IReadOnlyList<Aluguel> encerrados, DateOnly de, DateOnly ate)
    {
        var finalizados = encerrados.Where(a => a.Status == StatusAluguel.Finalizado).ToList();
        var cancelados = encerrados.Count(a => a.Status == StatusAluguel.Cancelado);
        var recebido = finalizados.Sum(a => a.ValorTotal ?? 0m);
        var ticket = finalizados.Count == 0 ? 0m : Math.Round(recebido / finalizados.Count, 2, MidpointRounding.AwayFromZero);
        var total = new FinanceiroTotal(recebido, finalizados.Count, cancelados, ticket, finalizados.Sum(Desconto));

        var porDiaMapa = finalizados.GroupBy(a => FusoBarraca.DiaLocal(a.FinalizadoEm!.Value))
            .ToDictionary(g => g.Key, g => (Recebido: g.Sum(a => a.ValorTotal ?? 0m), Qtd: g.Count()));
        var porDia = new List<FinanceiroDia>();
        for (var d = de; d <= ate; d = d.AddDays(1))
        {
            var (r, q) = porDiaMapa.GetValueOrDefault(d);
            porDia.Add(new FinanceiroDia(d, r, q));
        }

        var rateio = finalizados.SelectMany(Ratear).ToList();
        var porItem = rateio
            .GroupBy(p => p.Item.BarracaItem?.Nome ?? "")
            .Select(g => new FinanceiroItem(g.Key, g.Sum(p => p.Item.Quantidade), g.Sum(p => p.Valor)))
            .OrderByDescending(i => i.Recebido).ThenBy(i => i.Nome).ToList();
        var porModalidade = rateio
            .GroupBy(p => p.Item.Modalidade)
            .Select(g => new FinanceiroModalidade(EnumTextos.Modalidade[g.Key], g.Sum(p => p.Valor)))
            .OrderByDescending(m => m.Recebido).ThenBy(m => m.Modalidade).ToList();

        return new FinanceiroResponse(de, ate, total, porDia, porItem, porModalidade, PorAjudante(encerrados));
    }

    private static List<FinanceiroAjudante> PorAjudante(IReadOnlyList<Aluguel> encerrados)
    {
        var linhas = new Dictionary<Guid, (Usuario? Pessoa, int Alugou, decimal Recebeu, int Cancelou)>();
        // Guid.Empty representa "não registrado" (aluguéis anteriores à V8).
        void Somar(Guid? id, Usuario? pessoa, int alugou = 0, decimal recebeu = 0, int cancelou = 0)
        {
            var chave = id ?? Guid.Empty;
            var l = linhas.GetValueOrDefault(chave);
            linhas[chave] = (l.Pessoa ?? pessoa, l.Alugou + alugou, l.Recebeu + recebeu, l.Cancelou + cancelou);
        }

        foreach (var a in encerrados)
        {
            Somar(a.CriadoPorId, a.CriadoPor, alugou: 1);
            if (a.Status == StatusAluguel.Finalizado) Somar(a.EncerradoPorId, a.EncerradoPor, recebeu: a.ValorTotal ?? 0m);
            else Somar(a.EncerradoPorId, a.EncerradoPor, cancelou: 1);
        }

        return linhas
            .Select(kv => kv.Key == Guid.Empty
                ? new FinanceiroAjudante(null, NaoRegistrado, null, kv.Value.Alugou, kv.Value.Recebeu, kv.Value.Cancelou)
                : new FinanceiroAjudante(kv.Key, kv.Value.Pessoa?.Nome ?? "", kv.Value.Pessoa is { } p ? EnumTextos.PapelUsuario[p.Papel] : null,
                    kv.Value.Alugou, kv.Value.Recebeu, kv.Value.Cancelou))
            .OrderBy(f => f.UsuarioId is null).ThenByDescending(f => f.Recebeu).ThenBy(f => f.Nome)
            .ToList();
    }

    public static HojeResponse Hoje(IReadOnlyList<Aluguel> ativos, IReadOnlyList<Aluguel> encerradosHoje,
        IReadOnlyList<BarracaItem> itens, IReadOnlyDictionary<Guid, int> reposicoesHoje, DateTime agoraUtc)
    {
        var alugadas = ativos.SelectMany(a => a.Itens)
            .GroupBy(i => i.BarracaItemId).ToDictionary(g => g.Key, g => g.Sum(i => i.Quantidade));
        var ocupacao = itens.OrderBy(i => i.Nome)
            .Select(i => new PainelOcupacao(i.Nome, alugadas.GetValueOrDefault(i.Id),
                i.QuantidadeTotal + reposicoesHoje.GetValueOrDefault(i.Id))).ToList();

        var naRua = ativos
            .OrderBy(a => a.EncerramentoSolicitadoEm is null).ThenBy(a => a.EncerramentoSolicitadoEm).ThenBy(a => a.IniciadoEm)
            .Select(a => new NaRuaLinha(a.Id, a.IniciadoEm, a.ClienteNome, Resumo(a), ValorCalculado(a, agoraUtc),
                a.EncerramentoSolicitadoEm, Pessoa(a.CriadoPor)))
            .ToList();

        var encerrados = encerradosHoje.OrderByDescending(a => a.FinalizadoEm)
            .Select(a =>
            {
                var fin = a.Status == StatusAluguel.Finalizado;
                return new EncerradoLinha(a.Id, EnumTextos.StatusAluguel[a.Status], a.IniciadoEm, a.FinalizadoEm!.Value, Resumo(a),
                    fin ? a.ValorTotal : null,
                    fin ? ValorCalculado(a, a.FinalizadoEm.Value) : null,
                    fin ? ValorTabela(a, a.FinalizadoEm.Value) : null,
                    Desconto(a), Pessoa(a.CriadoPor), Pessoa(a.EncerradoPor));
            })
            .ToList();

        var finalizados = encerradosHoje.Where(a => a.Status == StatusAluguel.Finalizado).ToList();
        var resumo = new HojeResumo(
            finalizados.Sum(a => a.ValorTotal ?? 0m), finalizados.Count,
            encerradosHoje.Count(a => a.Status == StatusAluguel.Cancelado),
            ativos.Count, naRua.Sum(n => n.ValorAteAgora), ocupacao);

        return new HojeResponse(resumo, naRua, encerrados, agoraUtc);
    }

    public static List<PainelItemResumo> Resumo(Aluguel a) =>
        a.Itens.Select(i => new PainelItemResumo(i.BarracaItem?.Nome ?? "", i.Quantidade,
            EnumTextos.Modalidade[i.Modalidade], i.DuracaoHoras)).ToList();

    private static PainelPessoa? Pessoa(Usuario? u) => u is null ? null : new PainelPessoa(u.Id, u.Nome);
}
