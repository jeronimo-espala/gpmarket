using System.ComponentModel.DataAnnotations;

namespace GpMarket.Api.Dtos;

// ---------- Dono da barraca (app) ----------

/// <param name="PagarNoFim">Vazio = pagar no fim (app antigo, sem campos de pagamento).</param>
/// <param name="FormaPagamento">pix / dinheiro / cartao. Obrigatória ao pagar agora.</param>
/// <param name="ValorPago">Só ao pagar agora. Vazio = primeiro bloco de cobrança.</param>
/// <param name="Recebido">Só ao pagar agora: o dono já confirmou que recebeu.</param>
public record CriarAluguelRequest(
    [StringLength(120)] string? ClienteNome,
    [StringLength(20)] string? ClienteTelefone,
    [Required, MinLength(1)] List<CriarAluguelItemRequest> Itens,
    bool? PagarNoFim = null,
    string? FormaPagamento = null,
    [Range(typeof(decimal), "0", "99999999")] decimal? ValorPago = null,
    bool Recebido = false);

/// <param name="PrecoId">Opção de barraca_precos: já identifica o item e a modalidade.</param>
/// <param name="ValorUnitario">Preço cobrado por unidade. Vazio = valor da tabela.</param>
public record CriarAluguelItemRequest(
    [Required] Guid PrecoId,
    [Range(1, 1000)] int Quantidade,
    [Range(typeof(decimal), "0", "99999999")] decimal? ValorUnitario);

/// <param name="ValorTotal">Valor negociado com o cliente. Vazio = valor calculado pela regra.</param>
/// <param name="FormaPagamento">pix, dinheiro ou cartao. Obrigatória quando Recebido.</param>
/// <param name="Recebido">O dono já recebeu o pagamento ao encerrar.</param>
public record FinalizarAluguelRequest(
    [Range(typeof(decimal), "0", "99999999")] decimal? ValorTotal,
    string? FormaPagamento = null,
    bool Recebido = false);

/// <param name="FormaPagamento">pix, dinheiro ou cartao.</param>
public record FormaPagamentoRequest([Required] string? FormaPagamento);

/// <summary>Celular do cliente, digitado na tela do Pix para mandar pelo WhatsApp. Vazio apaga.</summary>
public record ClienteTelefoneRequest([MaxLength(20)] string? ClienteTelefone);

public record AluguelResponse(
    Guid Id,
    Guid BarracaId,
    string CodigoAcesso,
    string LinkCliente,
    string? ClienteNome,
    string? ClienteTelefone,
    int? NumeroDoDia,
    string Modo,
    string Status,
    double? Latitude,
    double? Longitude,
    double? PrecisaoMetros,
    string? LocalizacaoOrigem,
    DateTime? LocalizacaoEm,
    DateTime IniciadoEm,
    DateTime? FinalizadoEm,
    DateTime? EncerramentoSolicitadoEm,
    decimal? ValorTotal,
    decimal? ValorTotalCalculado,
    string? FormaPagamento,
    bool PagarNoFim,
    DateTime? PagoEm,
    List<AluguelItemResponse> Itens,
    List<string> Avisos);

public record AluguelItemResponse(
    Guid Id,
    Guid BarracaItemId,
    string Nome,
    int Quantidade,
    string Modalidade,
    int? DuracaoHoras,
    decimal ValorTabela,
    decimal ValorUnitario);

public record DisponibilidadeItemResponse(
    Guid BarracaItemId,
    string Nome,
    int QuantidadeTotal,
    int ReposicaoHoje,
    int QuantidadeAlugada,
    int QuantidadeDisponivel,
    List<PrecoResponse> Precos);

public record PrecoResponse(
    Guid Id,
    string Modalidade,
    int? DuracaoHoras,
    decimal Valor);

// ---------- Cliente (página web aberta pelo QR, sem login) ----------

/// <summary>Resumo para o cliente: não expõe nome nem telefone.</summary>
public record AluguelPublicoResponse(
    string BarracaNome,
    string Praia,
    string Status,
    bool LocalizacaoAtiva,
    bool LocalizacaoEnviada,
    DateTime? EncerramentoSolicitadoEm,
    List<AluguelPublicoItemResponse> Itens,
    PagamentoPublicoResponse? Pagamento);

/// <summary>
/// O que a página do cliente mostra sobre o pagamento. Situacao: "pagar_pix", "pagar_na_barraca" ou "pago".
/// Pix e WhatsApp só vêm em "pagar_pix". Ver Services/PagamentoPublico.cs.
/// </summary>
public record PagamentoPublicoResponse(
    string Situacao,
    decimal Valor,
    string? Forma,
    string? PixCopiaECola,
    string? WhatsAppBarraca);

public record AluguelPublicoItemResponse(
    string Nome,
    int Quantidade,
    string Modalidade,
    int? DuracaoHoras,
    decimal ValorUnitario);

public record LocalizacaoRequest(
    [Required, Range(-90, 90)] double? Latitude,
    [Required, Range(-180, 180)] double? Longitude,
    [Range(0, 100000)] double? PrecisaoMetros);
