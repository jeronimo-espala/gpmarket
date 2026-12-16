using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

public class AluguelServicePagamentoPublicoTests
{
    private const string Codigo = "ABCDEFGHJK";
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());

    private Aluguel NovoAluguel(
        FormaPagamento? forma = FormaPagamento.Pix, bool pagarNoFim = false, decimal? valor = 30m,
        DateTime? pagoEm = null, string? telefone = "(21) 99999-0000", string? chave = "+5521988887777")
    {
        var barraca = new Barraca
        {
            Id = Guid.NewGuid(), Nome = "Barraca do Zé", Praia = "Copacabana", Cidade = "Rio de Janeiro",
            Telefone = telefone, PixTipoChave = chave is null ? null : TipoChavePix.Telefone, PixChave = chave,
        };
        var a = new Aluguel
        {
            Id = Guid.NewGuid(), BarracaId = barraca.Id, Barraca = barraca, CodigoAcesso = Codigo,
            Status = StatusAluguel.Ativo, IniciadoEm = DateTime.UtcNow.AddHours(-1),
            FormaPagamento = forma, PagarNoFim = pagarNoFim, ValorTotal = valor, PagoEm = pagoEm,
        };
        repo.Alugueis.Add(a);
        return a;
    }

    private async Task<Dtos.PagamentoPublicoResponse?> Pagamento() => (await Service.ObterPublicoAsync(Codigo)).Valor!.Pagamento;

    [Fact]
    public async Task ObterPublico_pix_nao_pago_traz_copia_e_cola_e_whatsapp()
    {
        NovoAluguel();

        var p = (await Pagamento())!;

        Assert.Equal("pagar_pix", p.Situacao);
        Assert.Equal(30m, p.Valor);
        Assert.Equal("pix", p.Forma);
        Assert.Equal(PixCopiaECola.Gerar("+5521988887777", 30m, "Barraca do Zé", "Rio de Janeiro", Codigo), p.PixCopiaECola);
        Assert.Equal("5521999990000", p.WhatsAppBarraca);
    }

    [Fact]
    public async Task ObterPublico_pix_sem_chave_nao_traz_copia_e_cola_mas_traz_whatsapp()
    {
        NovoAluguel(chave: null);

        var p = (await Pagamento())!;

        Assert.Equal("pagar_pix", p.Situacao);
        Assert.Null(p.PixCopiaECola);
        Assert.Equal("5521999990000", p.WhatsAppBarraca);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("-")]
    [InlineData("  ")]
    public async Task ObterPublico_pix_sem_telefone_da_barraca_nao_traz_whatsapp(string? telefone)
    {
        NovoAluguel(telefone: telefone);

        var p = (await Pagamento())!;

        Assert.Equal("pagar_pix", p.Situacao);
        Assert.NotNull(p.PixCopiaECola);
        Assert.Null(p.WhatsAppBarraca);
    }

    [Theory]
    [InlineData(FormaPagamento.Dinheiro, "dinheiro")]
    [InlineData(FormaPagamento.Cartao, "cartao")]
    public async Task ObterPublico_dinheiro_ou_cartao_nao_pago_e_pagar_na_barraca(FormaPagamento forma, string texto)
    {
        NovoAluguel(forma: forma);

        var p = (await Pagamento())!;

        Assert.Equal("pagar_na_barraca", p.Situacao);
        Assert.Equal(texto, p.Forma);
        Assert.Null(p.PixCopiaECola);
        Assert.Null(p.WhatsAppBarraca);
    }

    [Theory]
    [InlineData(FormaPagamento.Cartao)]
    [InlineData(FormaPagamento.Pix)]
    public async Task ObterPublico_ja_pago_nao_cobra(FormaPagamento forma)
    {
        NovoAluguel(forma: forma, pagoEm: DateTime.UtcNow);

        var p = (await Pagamento())!;

        Assert.Equal("pago", p.Situacao);
        Assert.Equal(30m, p.Valor);
        Assert.Null(p.PixCopiaECola);
        Assert.Null(p.WhatsAppBarraca);
    }

    [Fact]
    public async Task ObterPublico_pagar_no_fim_nao_traz_pagamento()
    {
        NovoAluguel(forma: null, pagarNoFim: true, valor: null);

        Assert.Null(await Pagamento());
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public async Task ObterPublico_sem_valor_nao_traz_pagamento(int? valor)
    {
        NovoAluguel(valor: valor);

        Assert.Null(await Pagamento());
    }

    [Theory]
    [InlineData("+351 912 345 678", "351912345678")]
    [InlineData("021 99999-0000", "5521999990000")]
    [InlineData("(21) 99999-0000", "5521999990000")]
    [InlineData("-", null)]
    [InlineData(null, null)]
    public void NumeroWhatsApp_como_o_app(string? telefone, string? esperado) =>
        Assert.Equal(esperado, PagamentoPublico.NumeroWhatsApp(telefone));
}
