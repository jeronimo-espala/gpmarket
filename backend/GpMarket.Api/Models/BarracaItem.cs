namespace GpMarket.Api.Models;

/// <summary>
/// Tipo de item que a barraca aluga (guarda-sol, cadeira de praia, mesa...), controlado
/// por quantidade: o dono informa quantas unidades tem, não cadastra cada unidade.
/// </summary>
public class BarracaItem
{
    public Guid Id { get; set; }
    public Guid BarracaId { get; set; }
    public Barraca? Barraca { get; set; }
    public string Nome { get; set; } = string.Empty; // único dentro da barraca
    public int QuantidadeTotal { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }

    public List<BarracaPreco> Precos { get; set; } = [];
}
