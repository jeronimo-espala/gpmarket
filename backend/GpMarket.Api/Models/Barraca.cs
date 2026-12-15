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
    public TipoChavePix? PixTipoChave { get; set; }
    public string? PixChave { get; set; } // já normalizada para o tipo (ver Services/ChavePix.cs)
    public bool Ativa { get; set; } = true;
    /// <summary>Se o cliente envia a localização pelo link do aluguel. Só o admin muda.</summary>
    public bool LocalizacaoCliente { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
    public Guid DonoId { get; set; }
    public Usuario? Dono { get; set; }

    public List<BarracaItem> Itens { get; set; } = [];
    public List<Aluguel> Alugueis { get; set; } = [];
    public List<BarracaAjudante> Ajudantes { get; set; } = [];
}

public enum TipoChavePix
{
    Cpf,
    Cnpj,
    Email,
    Telefone,
    Aleatoria
}
