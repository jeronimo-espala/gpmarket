using System.Text;
using GpMarket.Api.Models;
using GpMarket.Api.Services.Painel;

namespace GpMarket.Api.Tests;

public class CsvFinanceiroTests
{
    private const string Cabecalho =
        "Data;Início;Fim;Status;Itens;Valor cobrado;Valor calculado;Valor de tabela;Desconto;Criado por;Encerrado por";

    // 02/12/2026 09:00 em Brasília = 12:00 UTC.
    private static readonly DateTime Nove = new(2026, 12, 2, 12, 0, 0, DateTimeKind.Utc);

    private static Aluguel Aluguel(StatusAluguel status, decimal? cobrado, string item = "Guarda-sol",
        Usuario? criou = null, Usuario? encerrou = null) => new()
    {
        Id = Guid.NewGuid(), Status = status, IniciadoEm = Nove, FinalizadoEm = Nove.AddHours(2), ValorTotal = cobrado,
        CriadoPor = criou, CriadoPorId = criou?.Id, EncerradoPor = encerrou, EncerradoPorId = encerrou?.Id,
        Itens =
        [
            new AluguelItem
            {
                Id = Guid.NewGuid(), Quantidade = 1, Modalidade = ModalidadeCobranca.Hora,
                ValorUnitario = 10, ValorTabela = 20, BarracaItem = new BarracaItem { Nome = item },
            },
        ],
    };

    private static Usuario Pessoa(string nome) => new() { Id = Guid.NewGuid(), Nome = nome };

    private static string[] Linhas(byte[] csv)
    {
        var texto = new UTF8Encoding(false).GetString(csv);
        return texto.TrimStart('﻿').Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
    }

    [Fact]
    public void Comeca_com_BOM_e_cabecalho()
    {
        var csv = CsvFinanceiro.Gerar([]);

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, csv[..3]);
        Assert.Equal([Cabecalho], Linhas(csv));
    }

    [Fact]
    public void Linha_de_finalizado_formata_pt_BR()
    {
        var csv = CsvFinanceiro.Gerar([Aluguel(StatusAluguel.Finalizado, 30, criou: Pessoa("Ana"), encerrou: Pessoa("Bruno"))]);

        Assert.Equal("02/12/2026;09:00;11:00;finalizado;1× Guarda-sol (hora);30,00;20,00;40,00;10,00;Ana;Bruno", Linhas(csv)[1]);
    }

    [Fact]
    public void Periodo_aparece_com_duracao()
    {
        var a = Aluguel(StatusAluguel.Finalizado, 10);
        a.Itens[0].Modalidade = ModalidadeCobranca.Periodo;
        a.Itens[0].DuracaoHoras = 4;

        Assert.Contains(";1× Guarda-sol (período 4h);", Linhas(CsvFinanceiro.Gerar([a]))[1]);
    }

    [Fact]
    public void Cancelado_tem_valores_vazios() =>
        Assert.Equal("02/12/2026;09:00;11:00;cancelado;1× Guarda-sol (hora);;;;;Não registrado;Não registrado",
            Linhas(CsvFinanceiro.Gerar([Aluguel(StatusAluguel.Cancelado, null)]))[1]);

    [Fact]
    public void Campo_com_ponto_e_virgula_e_aspas_e_escapado() =>
        Assert.Contains(";\"1× Mesa; \"\"grande\"\" (hora)\";",
            Linhas(CsvFinanceiro.Gerar([Aluguel(StatusAluguel.Finalizado, 10, item: "Mesa; \"grande\"")]))[1]);

    [Fact]
    public void Campo_que_comeca_com_igual_nao_vira_formula()
    {
        var linha = Linhas(CsvFinanceiro.Gerar([Aluguel(StatusAluguel.Finalizado, 10, criou: Pessoa("=HYPERLINK(\"x\")"))]))[1];

        Assert.Contains(";\"'=HYPERLINK(\"\"x\"\")\";", linha);
    }

    [Theory]
    [InlineData("+soma")] [InlineData("-1")] [InlineData("@cmd")]
    public void Outros_inicios_de_formula_ganham_apostrofo(string nome) =>
        Assert.EndsWith(";'" + nome + ";Não registrado",
            Linhas(CsvFinanceiro.Gerar([Aluguel(StatusAluguel.Finalizado, 10, criou: Pessoa(nome))]))[1]);

    [Fact]
    public void Ordena_por_fim_crescente()
    {
        var tarde = Aluguel(StatusAluguel.Finalizado, 10);
        tarde.FinalizadoEm = Nove.AddHours(5);
        var cedo = Aluguel(StatusAluguel.Finalizado, 10);

        var linhas = Linhas(CsvFinanceiro.Gerar([tarde, cedo]));

        Assert.StartsWith("02/12/2026;09:00;11:00", linhas[1]);
        Assert.StartsWith("02/12/2026;09:00;14:00", linhas[2]);
    }
}
