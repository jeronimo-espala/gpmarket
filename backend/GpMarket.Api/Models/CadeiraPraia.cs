namespace GpMarket.Api.Models;

/// <summary>
/// Cadeira de praia de uma barraca, disponível para aluguel.
/// </summary>
public class CadeiraPraia
{
    public Guid Id { get; set; }
    public Guid BarracaId { get; set; }
    public Barraca? Barraca { get; set; }
    public string Codigo { get; set; } = string.Empty; // único dentro da barraca, ex: "CD-01"
    public string? Descricao { get; set; }
    public bool Ativa { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
}
