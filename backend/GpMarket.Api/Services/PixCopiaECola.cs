using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace GpMarket.Api.Services;

/// <summary>
/// Código Pix "copia e cola" (BR Code estático) com valor. É o mesmo algoritmo do app
/// (mobile/src/lib/pix.ts): os dois têm de gerar o mesmo texto, e os testes conferem.
/// </summary>
public static partial class PixCopiaECola
{
    /// <param name="chave">Já no formato do Pix (normalizada ao salvar a barraca).</param>
    /// <param name="nome">Quem recebe; vai até 25 letras sem acento.</param>
    /// <param name="cidade">Cidade de quem recebe; até 15 letras sem acento.</param>
    /// <param name="identificador">Aparece no extrato de alguns bancos (até 25 letras/números).</param>
    public static string Gerar(string chave, decimal valor, string nome, string cidade, string? identificador)
    {
        var conta = Campo("00", "br.gov.bcb.pix") + Campo("01", chave);
        var txid = NaoAlfanumerico().Replace(identificador ?? "", "");
        if (txid.Length > 25) txid = txid[..25];
        if (txid.Length == 0) txid = "***";

        var semCrc =
            Campo("00", "01") +
            Campo("26", conta) +
            Campo("52", "0000") +
            Campo("53", "986") + // real
            Campo("54", valor.ToString("0.00", CultureInfo.InvariantCulture)) +
            Campo("58", "BR") +
            Campo("59", TextoSimples(nome, 25) is { Length: > 0 } n ? n : "RECEBEDOR") +
            Campo("60", TextoSimples(cidade, 15) is { Length: > 0 } c ? c : "BRASIL") +
            Campo("62", Campo("05", txid)) +
            "6304";
        return semCrc + Crc16(semCrc);
    }

    private static string Campo(string id, string valor) => id + valor.Length.ToString("00") + valor;

    // Nome e cidade só aceitam ASCII: tira acento e o que sobrar de estranho.
    private static string TextoSimples(string texto, int max)
    {
        var semAcento = new StringBuilder();
        foreach (var ch in texto.Normalize(NormalizationForm.FormD))
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                semAcento.Append(ch);
        var limpo = Espacos().Replace(NaoAlfanumericoOuEspaco().Replace(semAcento.ToString(), " "), " ")
            .Trim().ToUpperInvariant();
        if (limpo.Length > max) limpo = limpo[..max];
        return limpo.Trim();
    }

    // CRC16-CCITT-FALSE (polinômio 0x1021, início 0xFFFF), em 4 dígitos hexa maiúsculos.
    private static string Crc16(string texto)
    {
        var crc = 0xFFFF;
        foreach (var ch in texto)
        {
            crc ^= ch << 8;
            for (var b = 0; b < 8; b++)
                crc = (crc & 0x8000) != 0 ? ((crc << 1) ^ 0x1021) & 0xFFFF : (crc << 1) & 0xFFFF;
        }
        return crc.ToString("X4");
    }

    [GeneratedRegex("[^A-Za-z0-9]")]
    private static partial Regex NaoAlfanumerico();

    [GeneratedRegex("[^A-Za-z0-9 ]")]
    private static partial Regex NaoAlfanumericoOuEspaco();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacos();
}
