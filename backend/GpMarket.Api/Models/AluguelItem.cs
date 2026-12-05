namespace GpMarket.Api.Models;

/// <summary>
/// Um item (guarda-sol OU cadeira) de um aluguel. Modalidade, duração e valor são
/// copiados de <see cref="BarracaPreco"/> no momento do aluguel.
/// </summary>
public class AluguelItem
{
    public Guid Id { get; set; }
    public Guid AluguelId { get; set; }
    public Aluguel? Aluguel { get; set; }

    // Exatamente um dos dois é preenchido.
    public Guid? GuardaSolId { get; set; }
    public GuardaSol? GuardaSol { get; set; }
    public Guid? CadeiraPraiaId { get; set; }
    public CadeiraPraia? CadeiraPraia { get; set; }

    public ModalidadeCobranca Modalidade { get; set; }
    public int? DuracaoHoras { get; set; } // só em Modalidade.Periodo
    public decimal Valor { get; set; }
}
