namespace GpMarket.Api.Models;

/// <summary>
/// Quem entra no app: admin, dono de barraca ou ajudante.
/// O login fica na coluna "usuario" (propriedade Login, para não ficar Usuario.Usuario).
/// </summary>
public class Usuario
{
    public Guid Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Login { get; set; } = string.Empty;
    public string SenhaHash { get; set; } = string.Empty; // formato do PasswordHasher
    public PapelUsuario Papel { get; set; }
    public string? Cpf { get; set; } // só dígitos
    public string? Telefone { get; set; }
    public string? Email { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }
}

/// <summary>Gravado no banco como 'admin' / 'dono' / 'ajudante'.</summary>
public enum PapelUsuario
{
    Admin,
    Dono,
    Ajudante
}
