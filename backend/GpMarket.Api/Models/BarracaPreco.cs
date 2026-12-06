namespace GpMarket.Api.Models;

/// <summary>
/// Uma opção de preço de um item da barraca, configurada pelo dono.
/// Um item pode ter várias ao mesmo tempo (ex: hora, período de 4h e diária).
/// </summary>
public class BarracaPreco
{
    public Guid Id { get; set; }
    public Guid BarracaItemId { get; set; }
    public BarracaItem? BarracaItem { get; set; }
    public ModalidadeCobranca Modalidade { get; set; }
    public int? DuracaoHoras { get; set; } // só em Modalidade.Periodo
    public decimal Valor { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
}

/// <summary>Gravado no banco como 'hora' / 'diaria' / 'periodo'.</summary>
public enum ModalidadeCobranca
{
    Hora,
    Diaria,
    Periodo
}
