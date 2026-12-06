using System.Text.RegularExpressions;
using GpMarket.Api.Data;
using GpMarket.Api.Models;

namespace GpMarket.Api.Services;

/// <summary>
/// Validação e formato da chave Pix da barraca. O Pix só aceita a chave no formato exato
/// do tipo (é ela que vai no QR), então o que o dono digita é normalizado antes de gravar:
/// cpf/cnpj só dígitos, telefone +55DDDNUMERO, e-mail minúsculo, aleatória UUID minúsculo.
/// </summary>
public static partial class ChavePix
{
    /// <summary>Mensagem de erro, ou null se estiver certo (inclusive sem chave nenhuma).</summary>
    public static string? Validar(string? tipoTexto, string? chave)
    {
        var semTipo = string.IsNullOrWhiteSpace(tipoTexto);
        var semChave = string.IsNullOrWhiteSpace(chave);
        if (semTipo && semChave) return null;
        if (semTipo) return "Escolha o tipo da chave Pix.";
        if (semChave) return "Informe a chave Pix.";

        if (!TryTipo(tipoTexto!, out var tipo))
            return "Tipo de chave Pix inválido. Use: " + string.Join(", ", EnumTextos.TipoChavePix.Values) + ".";

        return Formatar(tipo, chave!) is null ? tipo switch
        {
            TipoChavePix.Cpf => "CPF inválido. Confira os 11 números.",
            TipoChavePix.Cnpj => "CNPJ inválido. Confira os 14 números.",
            TipoChavePix.Email => "E-mail inválido.",
            TipoChavePix.Telefone => "Celular inválido. Use DDD + número, ex: (21) 99999-9999.",
            _ => "Chave aleatória inválida. Copie a chave do app do banco, ex: 123e4567-e89b-12d3-a456-426614174000.",
        } : null;
    }

    /// <summary>Tipo e chave prontos para gravar. Chamar só depois de <see cref="Validar"/>.</summary>
    public static (TipoChavePix?, string?) Normalizar(string? tipoTexto, string? chave)
    {
        if (string.IsNullOrWhiteSpace(tipoTexto) || string.IsNullOrWhiteSpace(chave) || !TryTipo(tipoTexto, out var tipo))
            return (null, null);
        var formatada = Formatar(tipo, chave);
        return formatada is null ? (null, null) : (tipo, formatada);
    }

    private static bool TryTipo(string texto, out TipoChavePix tipo)
    {
        var achou = EnumTextos.TipoChavePix.FirstOrDefault(p => p.Value == texto.Trim().ToLowerInvariant());
        tipo = achou.Key;
        return achou.Value is not null;
    }

    private static string? Formatar(TipoChavePix tipo, string chave)
    {
        chave = chave.Trim();
        var digitos = new string(chave.Where(char.IsAsciiDigit).ToArray());
        switch (tipo)
        {
            case TipoChavePix.Cpf:
                return digitos.Length == 11 && SoNumerosESeparadores(chave) && DigitosOk(digitos, 9, [10, 9, 8, 7, 6, 5, 4, 3, 2]) ? digitos : null;
            case TipoChavePix.Cnpj:
                return digitos.Length == 14 && SoNumerosESeparadores(chave) && DigitosOk(digitos, 12, [5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2]) ? digitos : null;
            case TipoChavePix.Email:
                var email = chave.ToLowerInvariant();
                return email.Length <= 77 && Email().IsMatch(email) ? email : null;
            case TipoChavePix.Telefone:
                if (!Regex.IsMatch(chave, @"^\+?[\d\s().-]+$")) return null;
                // Sem +55: DDD + número, com ou sem 0 na frente. Só celular/fixo do Brasil.
                var nacional = chave.StartsWith('+') ? digitos : "55" + digitos.TrimStart('0');
                return Regex.IsMatch(nacional, @"^55[1-9]{2}\d{8,9}$") ? "+" + nacional : null;
            case TipoChavePix.Aleatoria:
                return Guid.TryParseExact(chave, "D", out var g) ? g.ToString("D") : null;
            default:
                return null;
        }
    }

    private static bool SoNumerosESeparadores(string s) => s.All(c => char.IsAsciiDigit(c) || c is '.' or '-' or '/' or ' ');

    // Dígitos verificadores de CPF/CNPJ (módulo 11). Sequências repetidas (111.111.111-11) não valem.
    private static bool DigitosOk(string n, int tamanhoBase, int[] pesos)
    {
        if (n.Distinct().Count() == 1) return false;
        for (var k = 0; k < 2; k++)
        {
            var tamanho = tamanhoBase + k;
            var p = k == 0 ? pesos : [pesos[0] + 1, .. pesos];
            var soma = 0;
            for (var i = 0; i < tamanho; i++) soma += (n[i] - '0') * p[i];
            var resto = soma % 11;
            var dv = resto < 2 ? 0 : 11 - resto;
            if (n[tamanho] - '0' != dv) return false;
        }
        return true;
    }

    [GeneratedRegex(@"^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,}$")]
    private static partial Regex Email();
}
