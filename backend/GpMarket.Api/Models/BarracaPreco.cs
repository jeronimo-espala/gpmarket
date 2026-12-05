namespace GpMarket.Api.Models;

/// <summary>
/// Uma opção de preço configurada pelo dono da barraca, por tipo de item e modalidade.
/// A barraca pode oferecer várias ao mesmo tempo (ex: hora, período de 4h e diária).
/// </summary>
public class BarracaPreco
{
    public Guid Id { get; set; }
    public Guid BarracaId { get; set; }
    public Barraca? Barraca { get; set; }
    public TipoItem TipoItem { get; set; }
    public ModalidadeCobranca Modalidade { get; set; }
    public int? DuracaoHoras { get; set; } // só em Modalidade.Periodo
    public decimal Valor { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
}

/// <summary>Gravado no banco como 'guarda_sol' / 'cadeira_praia'.</summary>
public enum TipoItem
{
    GuardaSol,
    CadeiraPraia
}

/// <summary>Gravado no banco como 'hora' / 'diaria' / 'periodo'.</summary>
public enum ModalidadeCobranca
{
    Hora,
    Diaria,
    Periodo
}
