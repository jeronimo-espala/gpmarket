namespace GpMarket.Api.Models;

/// <summary>
/// Barraca de praia: quem disponibiliza cadeiras e guarda-sóis para aluguel.
/// </summary>
public class Barraca
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public string? Telefone { get; set; }
    public string Praia { get; set; } = string.Empty;
    public string Cidade { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty; // UF, ex: "SP"
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public bool Ativa { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }

    public List<GuardaSol> GuardaSois { get; set; } = [];
    public List<CadeiraPraia> CadeirasPraia { get; set; } = [];
    public List<BarracaPreco> Precos { get; set; } = [];
    public List<Aluguel> Alugueis { get; set; } = [];
}
