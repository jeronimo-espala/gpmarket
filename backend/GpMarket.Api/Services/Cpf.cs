namespace GpMarket.Api.Services;

/// <summary>Validação de CPF e dos dígitos verificadores (módulo 11) compartilhados com o CNPJ.</summary>
public static class Cpf
{
    /// <summary>11 dígitos se o CPF for válido (aceita ".", "-", "/" e espaço), senão null.</summary>
    public static string? Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return null;
        texto = texto.Trim();
        if (!texto.All(c => char.IsAsciiDigit(c) || c is '.' or '-' or '/' or ' ')) return null;
        var digitos = new string(texto.Where(char.IsAsciiDigit).ToArray());
        return digitos.Length == 11 && DigitosOk(digitos, 9, [10, 9, 8, 7, 6, 5, 4, 3, 2]) ? digitos : null;
    }

    // Sequências repetidas (111.111.111-11) não valem.
    internal static bool DigitosOk(string n, int tamanhoBase, int[] pesos)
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
}
