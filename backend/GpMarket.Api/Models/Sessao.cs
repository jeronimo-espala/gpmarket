namespace GpMarket.Api.Models;

/// <summary>
/// Login feito em um aparelho. Guarda só o SHA-256 (hex) do token, nunca o token em si.
/// </summary>
public class Sessao
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public Usuario? Usuario { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime CriadoEm { get; set; }
    public DateTime ExpiraEm { get; set; }
    public DateTime UltimoUsoEm { get; set; }
}
