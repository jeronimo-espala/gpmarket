namespace GpMarket.Api.Models;

/// <summary>
/// Reforço (ou retirada, se negativo) do estoque de um item lançado pelo dono.
/// Vale só no dia de Brasília em que foi feito.
/// </summary>
public class BarracaItemReposicao
{
    public Guid Id { get; set; }
    public Guid BarracaItemId { get; set; }
    public BarracaItem? BarracaItem { get; set; }
    public int Quantidade { get; set; } // nunca 0
    public Guid? CriadoPorId { get; set; }
    public DateTime CriadoEm { get; set; }
}
