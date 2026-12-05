namespace GpMarket.Api.Models;

/// <summary>
/// Guarda-sol de uma barraca, disponível para aluguel.
/// </summary>
public class GuardaSol
{
    public Guid Id { get; set; }
    public Guid BarracaId { get; set; }
    public Barraca? Barraca { get; set; }
    public string Codigo { get; set; } = string.Empty; // único dentro da barraca, ex: "GS-01"
    public string? Descricao { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
}
