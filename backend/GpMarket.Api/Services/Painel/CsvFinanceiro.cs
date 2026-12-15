using System.Globalization;
using System.Text;
using GpMarket.Api.Data;
using GpMarket.Api.Models;

namespace GpMarket.Api.Services.Painel;

/// <summary>
/// Planilha do financeiro: um aluguel encerrado por linha, no formato que o Excel em pt-BR abre
/// direto (separador ";", vírgula decimal, UTF-8 com BOM). Sem telefone do cliente.
/// </summary>
public static class CsvFinanceiro
{
    private const string Cabecalho =
        "Data;Início;Fim;Status;Itens;Valor cobrado;Valor calculado;Valor de tabela;Desconto;Criado por;Encerrado por";

    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static byte[] Gerar(IReadOnlyList<Aluguel> encerrados)
    {
        var sb = new StringBuilder();
        sb.Append(Cabecalho).Append("\r\n");

        foreach (var a in encerrados.OrderBy(a => a.FinalizadoEm))
        {
            var inicio = FusoBarraca.ParaLocal(a.IniciadoEm);
            var fim = FusoBarraca.ParaLocal(a.FinalizadoEm!.Value);
            var fin = a.Status == StatusAluguel.Finalizado;

            string[] campos =
            [
                fim.ToString("dd/MM/yyyy", PtBr),
                inicio.ToString("HH:mm", PtBr),
                fim.ToString("HH:mm", PtBr),
                EnumTextos.StatusAluguel[a.Status],
                string.Join("; ", a.Itens.Select(DescreverItem)),
                fin ? Valor(a.ValorTotal) : "",
                fin ? Valor(PainelCalculos.ValorCalculado(a, a.FinalizadoEm.Value)) : "",
                fin ? Valor(PainelCalculos.ValorTabela(a, a.FinalizadoEm.Value)) : "",
                fin ? Valor(PainelCalculos.Desconto(a)) : "",
                a.CriadoPor?.Nome ?? PainelCalculos.NaoRegistrado,
                a.EncerradoPor?.Nome ?? PainelCalculos.NaoRegistrado,
            ];
            sb.AppendJoin(';', campos.Select(Campo)).Append("\r\n");
        }

        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(sb.ToString())];
    }

    private static string DescreverItem(AluguelItem i)
    {
        var modalidade = i.Modalidade switch
        {
            ModalidadeCobranca.Periodo => $"período {i.DuracaoHoras}h",
            ModalidadeCobranca.Diaria => "diária",
            _ => "hora",
        };
        return $"{i.Quantidade}× {i.BarracaItem?.Nome} ({modalidade})";
    }

    private static string Valor(decimal? v) => v is { } d ? d.ToString("F2", PtBr) : "";

    /// <summary>
    /// Texto que começa com = + - @ viraria fórmula na planilha: ganha um apóstrofo na frente.
    /// Depois, campo com ; aspas ou quebra de linha vai entre aspas (aspas internas duplicadas).
    /// </summary>
    private static string Campo(string texto)
    {
        if (texto.Length > 0 && "=+-@".Contains(texto[0])) texto = "'" + texto;
        return texto.IndexOfAny([';', '"', '\r', '\n']) >= 0
            ? "\"" + texto.Replace("\"", "\"\"") + "\""
            : texto;
    }
}
