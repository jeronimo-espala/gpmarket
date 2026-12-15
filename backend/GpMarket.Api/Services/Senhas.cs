using System.Security.Cryptography;
using GpMarket.Api.Models;
using Microsoft.AspNetCore.Identity;
using System.Buffers.Text;

namespace GpMarket.Api.Services;

public static class Senhas
{
    public const int TamanhoMinimo = 12;
    public const int TamanhoMaximo = 128;
    public const string Regra = "Use 12 caracteres ou mais, com letra maiúscula, letra minúscula, número e caractere especial.";

    private static readonly PasswordHasher<Usuario> Hasher = new();

    /// <summary>null se a senha serve, senão uma frase curta dizendo o que falta.</summary>
    public static string? Problema(string senha, string login)
    {
        senha ??= "";
        if (senha.Length < TamanhoMinimo) return $"A senha precisa de pelo menos {TamanhoMinimo} caracteres.";
        if (senha.Length > TamanhoMaximo) return $"A senha pode ter no máximo {TamanhoMaximo} caracteres.";
        if (!senha.Any(char.IsUpper)) return "A senha precisa de pelo menos uma letra maiúscula.";
        if (!senha.Any(char.IsLower)) return "A senha precisa de pelo menos uma letra minúscula.";
        if (!senha.Any(char.IsDigit)) return "A senha precisa de pelo menos um número.";
        if (!senha.Any(c => !char.IsLetterOrDigit(c) && !char.IsWhiteSpace(c)))
            return "A senha precisa de pelo menos um caractere especial.";
        if (!string.IsNullOrWhiteSpace(login) && senha.Contains(login.Trim(), StringComparison.OrdinalIgnoreCase))
            return "A senha não pode conter o login.";
        return null;
    }

    public static string NovoToken() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));

    public static string HashToken(string token) => Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    public static string HashSenha(Usuario u, string senha) => Hasher.HashPassword(u, senha);

    public static bool Confere(Usuario u, string senha) =>
        Hasher.VerifyHashedPassword(u, u.SenhaHash, senha) != PasswordVerificationResult.Failed;
}
