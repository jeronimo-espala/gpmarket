using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.Extensions.Configuration;

namespace GpMarket.Api.Tests;

/// <summary>Forma e momento do pagamento ao criar o aluguel.</summary>
public class AluguelServicePagamentoTests
{
    private readonly FakeAluguelRepository repo = new();
    private AluguelService Service => new(repo, new ConfigurationBuilder().Build(), new FakeFilaNotificacoes());
    private readonly Guid barraca = Guid.NewGuid();
    private readonly Guid usuario = Guid.NewGuid();

    private BarracaPreco NovoPreco()
    {
        var item = new BarracaItem { Id = Guid.NewGuid(), BarracaId = barraca, Nome = "Guarda-sol", QuantidadeTotal = 10, Ativo = true };
        var preco = new BarracaPreco
        {
            Id = Guid.NewGuid(), BarracaItemId = item.Id, BarracaItem = item,
            Modalidade = ModalidadeCobranca.Diaria, Valor = 50m, Ativo = true,
        };
        repo.Precos.Add(preco);
        return preco;
    }

    private async Task<(Resultado<AluguelResponse> Resultado, Aluguel? Aluguel)> Criar(
        bool? pagarNoFim = null, string? forma = null, decimal? valorPago = null, bool recebido = false)
    {
        var preco = NovoPreco();
        var r = await Service.CriarAsync(barraca, usuario,
            new CriarAluguelRequest(null, null, [new(preco.Id, 2, null)], pagarNoFim, forma, valorPago, recebido));
        return (r, r.Sucesso ? repo.Alugueis.Single(a => a.Id == r.Valor!.Id) : null);
    }

    [Fact]
    public async Task Criar_sem_campos_de_pagamento_fica_para_o_fim()
    {
        var preco = NovoPreco();
        var r = await Service.CriarAsync(barraca, usuario, new CriarAluguelRequest(null, null, [new(preco.Id, 2, null)]));

        Assert.True(r.Sucesso);
        var a = repo.Alugueis.Single();
        Assert.True(a.PagarNoFim);
        Assert.Null(a.PagoEm);
        Assert.Null(a.ValorTotal);
        Assert.Null(a.FormaPagamento);
    }

    [Fact]
    public async Task Criar_pagar_agora_usa_primeiro_bloco_e_fica_a_receber()
    {
        var (r, a) = await Criar(pagarNoFim: false, forma: "pix");

        Assert.True(r.Sucesso);
        Assert.Equal(100m, a!.ValorTotal);
        Assert.Equal(FormaPagamento.Pix, a.FormaPagamento);
        Assert.Null(a.PagoEm);
        Assert.False(a.PagarNoFim);
        Assert.Equal("pix", r.Valor!.FormaPagamento);
    }

    [Fact]
    public async Task Criar_pagar_agora_com_valor_combinado()
    {
        var (r, a) = await Criar(pagarNoFim: false, forma: "dinheiro", valorPago: 80m, recebido: true);

        Assert.True(r.Sucesso);
        Assert.Equal(80m, a!.ValorTotal);
        Assert.Equal(a.IniciadoEm, a.PagoEm);
    }

    [Fact]
    public async Task Criar_pagar_agora_sem_forma_e_invalido()
    {
        var (semForma, _) = await Criar(pagarNoFim: false, forma: null);
        Assert.False(semForma.Sucesso);
        Assert.Equal(TipoFalha.Invalido, semForma.Falha);

        var (invalida, _) = await Criar(pagarNoFim: false, forma: "boleto");
        Assert.False(invalida.Sucesso);
        Assert.Equal(TipoFalha.Invalido, invalida.Falha);
        Assert.Equal("Forma de pagamento inválida. Use: pix, dinheiro, cartao.", invalida.Mensagem);
    }

    [Fact]
    public async Task Criar_pagar_no_fim_ignora_valor_e_recebido()
    {
        var (r, a) = await Criar(pagarNoFim: true, forma: "cartao", valorPago: 80m, recebido: true);

        Assert.True(r.Sucesso);
        Assert.Null(a!.ValorTotal);
        Assert.Null(a.PagoEm);
        Assert.Equal(FormaPagamento.Cartao, a.FormaPagamento);
    }
}
