namespace GpMarket.Api.Models;

/// <summary>
/// Vínculo de um ajudante com uma barraca do dono (chave composta barraca + usuário).
/// </summary>
public class BarracaAjudante
{
    public Guid BarracaId { get; set; }
    public Guid UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public DateTime CriadoEm { get; set; }
}
