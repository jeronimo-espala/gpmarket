using GpMarket.Api.Models;

namespace GpMarket.Api.Services;

/// <summary>
/// Regra de cálculo do valor sugerido de um aluguel. O dono pode cobrar outro valor
/// (negociado com o cliente) ao finalizar.
///
/// Cada linha: valor unitário × quantidade × unidades de tempo iniciadas, com no mínimo 1:
/// - hora: 2h10 = 3 horas;
/// - período de N horas: 5h num período de 4h = 2 períodos;
/// - diária: blocos de 24h iniciados (9h às 17h = 1 diária; 9h às 10h do dia seguinte = 2).
/// </summary>
public static class CalculoAluguel
{
    public static decimal ValorTotal(IEnumerable<AluguelItem> itens, DateTime inicio, DateTime fim)
    {
        var horas = Math.Max(0, (fim - inicio).TotalHours);
        return itens.Sum(i => i.ValorUnitario * i.Quantidade * Unidades(i, horas));
    }

    public static int Unidades(AluguelItem item, double horasDecorridas)
    {
        var horasPorUnidade = item.Modalidade switch
        {
            ModalidadeCobranca.Hora => 1,
            ModalidadeCobranca.Periodo => item.DuracaoHoras ?? 1,
            ModalidadeCobranca.Diaria => 24,
            _ => throw new ArgumentOutOfRangeException(nameof(item), item.Modalidade, null)
        };

        // Arredonda a 6 casas antes do teto para que 2h exatas (que podem virar
        // 2,0000000001 em ponto flutuante) não contem como 3 horas.
        var unidades = (int)Math.Ceiling(Math.Round(horasDecorridas / horasPorUnidade, 6));
        return Math.Max(1, unidades);
    }
}
