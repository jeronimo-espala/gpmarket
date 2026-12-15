namespace GpMarket.Api.Models;

/// <summary>
/// Celular que recebe as notificações push da barraca (dono, ajudante...).
/// O token é da Expo (ExponentPushToken[...]); é único por barraca, então o mesmo celular
/// pode receber o push de várias barracas. UsuarioId é quem registrou o celular.
/// </summary>
public class BarracaDispositivo
{
    public Guid Id { get; set; }
    public Guid BarracaId { get; set; }
    public Barraca? Barraca { get; set; }
    public Guid UsuarioId { get; set; }
    public string TokenPush { get; set; } = string.Empty;
    public PlataformaDispositivo Plataforma { get; set; }
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
}

/// <summary>Gravado no banco como 'android' / 'ios'.</summary>
public enum PlataformaDispositivo
{
    Android,
    Ios
}
