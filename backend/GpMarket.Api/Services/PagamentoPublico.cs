using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;

namespace GpMarket.Api.Services;

/// <summary>
/// Cobrança que a página do cliente mostra. Só informa: quem marca como pago é o dono ("Recebi").
/// </summary>
public static class PagamentoPublico
{
    /// <summary>Null quando não há nada a mostrar (paga no fim ou sem valor).</summary>
    public static PagamentoPublicoResponse? Montar(Aluguel aluguel)
    {
        if (aluguel.PagarNoFim || aluguel.ValorTotal is not > 0m)
            return null;

        var valor = aluguel.ValorTotal.Value;
        var forma = aluguel.FormaPagamento is { } f ? EnumTextos.FormaPagamento[f] : null;

        if (aluguel.PagoEm is not null)
            return new PagamentoPublicoResponse("pago", valor, forma, null, null);
        if (aluguel.FormaPagamento != FormaPagamento.Pix)
            return new PagamentoPublicoResponse("pagar_na_barraca", valor, forma, null, null);

        var barraca = aluguel.Barraca!;
        var pix = string.IsNullOrEmpty(barraca.PixChave)
            ? null
            : PixCopiaECola.Gerar(barraca.PixChave, valor, barraca.Nome, barraca.Cidade, aluguel.CodigoAcesso);
        return new PagamentoPublicoResponse("pagar_pix", valor, forma, pix, NumeroWhatsApp(barraca.Telefone));
    }

    /// <summary>
    /// Número no formato do wa.me, como o numeroWhatsApp do app (mobile/src/lib/whatsapp.ts):
    /// só dígitos com o código do país; sem "+", conta como número do Brasil. Sem dígitos, null.
    /// </summary>
    public static string? NumeroWhatsApp(string? telefone)
    {
        if (telefone is null) return null;
        var digitos = new string(telefone.Where(char.IsAsciiDigit).ToArray());
        if (digitos.Length == 0) return null;
        if (telefone.Trim().StartsWith('+')) return digitos;
        var semZero = digitos.TrimStart('0');
        if (semZero.Length == 0) return null;
        return semZero.Length <= 11 ? "55" + semZero : semZero;
    }
}
