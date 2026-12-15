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
    public async Task Encerrados_a_receber_lista_so_finalizados_sem_pagamento_dos_ultimos_7_dias()
    {
        Aluguel Novo(StatusAluguel status, DateTime? finalizadoEm, DateTime? pagoEm) => new()
        {
            Id = Guid.NewGuid(), BarracaId = barraca, Status = status, FinalizadoEm = finalizadoEm, PagoEm = pagoEm,
            ValorTotal = 50m, PagarNoFim = true,
        };
        var recente = Novo(StatusAluguel.Finalizado, DateTime.UtcNow.AddDays(-1), null);
        repo.Alugueis.Add(recente);
        repo.Alugueis.Add(Novo(StatusAluguel.Finalizado, DateTime.UtcNow.AddDays(-8), null));
        repo.Alugueis.Add(Novo(StatusAluguel.Finalizado, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow));
        repo.Alugueis.Add(Novo(StatusAluguel.Ativo, null, null));
        repo.Alugueis.Add(Novo(StatusAluguel.Cancelado, DateTime.UtcNow.AddDays(-1), null));

        var r = await Service.ListarEncerradosAReceberAsync(barraca);

        Assert.True(r.Sucesso);
        Assert.Equal(recente.Id, Assert.Single(r.Valor!).Id);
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

    private async Task<Guid> CriarId(bool pagarNoFim, string? forma = null, decimal? valorPago = null, bool recebido = false)
    {
        var (r, _) = await Criar(pagarNoFim, forma, valorPago, recebido);
        Assert.True(r.Sucesso);
        return r.Valor!.Id;
    }

    private Aluguel Buscar(Guid id) => repo.Alugueis.Single(a => a.Id == id);

    [Fact]
    public async Task Finalizar_pago_agora_mantem_valor_total()
    {
        var id = await CriarId(false, "pix", 100m, true);

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(250m));

        Assert.True(r.Sucesso);
        var a = Buscar(id);
        Assert.Equal(100m, a.ValorTotal);
        Assert.Equal(StatusAluguel.Finalizado, a.Status);
    }

    [Fact]
    public async Task Finalizar_no_fim_com_recebido_grava_forma_e_hora()
    {
        var id = await CriarId(true);

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(70m, "cartao", true));

        Assert.True(r.Sucesso);
        var a = Buscar(id);
        Assert.Equal(70m, a.ValorTotal);
        Assert.Equal(FormaPagamento.Cartao, a.FormaPagamento);
        Assert.Equal(a.FinalizadoEm, a.PagoEm);
    }

    [Fact]
    public async Task Finalizar_no_fim_pix_sem_recebido_fica_a_receber()
    {
        var id = await CriarId(true);

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(70m, "pix", false));

        Assert.True(r.Sucesso);
        var a = Buscar(id);
        Assert.Null(a.PagoEm);
        Assert.Equal(FormaPagamento.Pix, a.FormaPagamento);
    }

    [Fact]
    public async Task Finalizar_no_fim_ja_recebido_mantem_valor_total()
    {
        var id = await CriarId(true);
        var antes = Buscar(id);
        antes.ValorTotal = 55m;
        antes.FormaPagamento = FormaPagamento.Dinheiro;
        antes.PagoEm = DateTime.UtcNow;

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(999m));

        Assert.True(r.Sucesso);
        Assert.Equal(55m, Buscar(id).ValorTotal);
    }

    [Fact]
    public async Task Finalizar_recebido_sem_forma_no_pedido_usa_a_da_criacao()
    {
        var id = await CriarId(true, "cartao");

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(70m, null, true));

        Assert.True(r.Sucesso);
        var a = Buscar(id);
        Assert.Equal(FormaPagamento.Cartao, a.FormaPagamento);
        Assert.NotNull(a.PagoEm);
        Assert.Equal(70m, a.ValorTotal);
    }

    [Fact]
    public async Task Finalizar_recebido_sem_forma_e_invalido()
    {
        var id = await CriarId(true);

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(70m, null, true));

        Assert.False(r.Sucesso);
        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Equal(StatusAluguel.Ativo, Buscar(id).Status);
    }

    [Fact]
    public async Task Finalizar_forma_invalida_nao_encerra()
    {
        var id = await CriarId(true);

        var r = await Service.FinalizarAsync(id, usuario, new FinalizarAluguelRequest(70m, "boleto", false));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Equal(StatusAluguel.Ativo, Buscar(id).Status);
    }

    [Fact]
    public async Task Receber_marca_pago_e_forma()
    {
        var id = await CriarId(false, "pix", 100m);

        var r = await Service.ReceberAsync(id, new FormaPagamentoRequest("pix"));

        Assert.True(r.Sucesso);
        var a = Buscar(id);
        Assert.NotNull(a.PagoEm);
        Assert.Equal(FormaPagamento.Pix, a.FormaPagamento);
    }

    [Fact]
    public async Task Receber_duas_vezes_mantem_a_primeira_hora()
    {
        var id = await CriarId(false, "pix", 100m);

        Assert.True((await Service.ReceberAsync(id, new FormaPagamentoRequest("pix"))).Sucesso);
        var primeira = Buscar(id).PagoEm;
        Assert.True((await Service.ReceberAsync(id, new FormaPagamentoRequest("dinheiro"))).Sucesso);

        var a = Buscar(id);
        Assert.Equal(primeira, a.PagoEm);
        Assert.Equal(FormaPagamento.Dinheiro, a.FormaPagamento);
    }

    [Fact]
    public async Task Receber_cancelado_da_conflito()
    {
        var id = await CriarId(false, "pix", 100m);
        await Service.CancelarAsync(id, usuario);

        var r = await Service.ReceberAsync(id, new FormaPagamentoRequest("pix"));

        Assert.Equal(TipoFalha.Conflito, r.Falha);
        Assert.Null(Buscar(id).PagoEm);
    }

    [Fact]
    public async Task Receber_inexistente_e_forma_invalida()
    {
        Assert.Equal(TipoFalha.NaoEncontrado,
            (await Service.ReceberAsync(Guid.NewGuid(), new FormaPagamentoRequest("pix"))).Falha);

        var id = await CriarId(false, "pix", 100m);
        Assert.Equal(TipoFalha.Invalido, (await Service.ReceberAsync(id, new FormaPagamentoRequest(" "))).Falha);
        Assert.Equal(TipoFalha.Invalido, (await Service.ReceberAsync(id, new FormaPagamentoRequest("boleto"))).Falha);
        Assert.Null(Buscar(id).PagoEm);
    }

    [Fact]
    public async Task Trocar_forma_nao_mexe_em_pago_em()
    {
        var id = await CriarId(false, "pix", 100m, true);
        var pagoEm = Buscar(id).PagoEm;

        var r = await Service.TrocarFormaPagamentoAsync(id, new FormaPagamentoRequest("dinheiro"));

        Assert.True(r.Sucesso);
        var a = Buscar(id);
        Assert.Equal(FormaPagamento.Dinheiro, a.FormaPagamento);
        Assert.Equal(pagoEm, a.PagoEm);
    }

    [Fact]
    public async Task Trocar_forma_vale_no_historico_e_nao_em_cancelado()
    {
        var finalizado = await CriarId(true);
        await Service.FinalizarAsync(finalizado, usuario, new FinalizarAluguelRequest(null));
        Assert.True((await Service.TrocarFormaPagamentoAsync(finalizado, new FormaPagamentoRequest("cartao"))).Sucesso);

        var cancelado = await CriarId(true);
        await Service.CancelarAsync(cancelado, usuario);
        Assert.Equal(TipoFalha.Conflito,
            (await Service.TrocarFormaPagamentoAsync(cancelado, new FormaPagamentoRequest("cartao"))).Falha);
    }
}
