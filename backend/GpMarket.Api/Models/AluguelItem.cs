namespace GpMarket.Api.Models;

/// <summary>
/// Um item da barraca alugado, com a quantidade. Modalidade, duração e <see cref="ValorTabela"/>
/// são copiados de <see cref="BarracaPreco"/> no momento do aluguel; <see cref="ValorUnitario"/>
/// é o preço cobrado, que o dono pode editar.
/// </summary>
public class AluguelItem
{
    public Guid Id { get; set; }
    public Guid AluguelId { get; set; }
    public Aluguel? Aluguel { get; set; }
    public Guid BarracaItemId { get; set; }
    public BarracaItem? BarracaItem { get; set; }
    public int Quantidade { get; set; }
    public ModalidadeCobranca Modalidade { get; set; }
    public int? DuracaoHoras { get; set; } // só em Modalidade.Periodo
    public decimal ValorTabela { get; set; }
    public decimal ValorUnitario { get; set; }
}
