using System.ComponentModel.DataAnnotations;

namespace GpMarket.Api.Dtos;

// ---------- Dono da barraca (app) ----------

public record CriarAluguelRequest(
    [StringLength(120)] string? ClienteNome,
    [StringLength(20)] string? ClienteTelefone,
    [Required, MinLength(1)] List<CriarAluguelItemRequest> Itens);

/// <param name="PrecoId">Opção de barraca_precos: já identifica o item e a modalidade.</param>
/// <param name="ValorUnitario">Preço cobrado por unidade. Vazio = valor da tabela.</param>
public record CriarAluguelItemRequest(
    [Required] Guid PrecoId,
    [Range(1, 1000)] int Quantidade,
    [Range(typeof(decimal), "0", "99999999")] decimal? ValorUnitario);

/// <param name="ValorTotal">Valor negociado com o cliente. Vazio = valor calculado pela regra.</param>
public record FinalizarAluguelRequest(
    [Range(typeof(decimal), "0", "99999999")] decimal? ValorTotal);

public record AluguelResponse(
    Guid Id,
    Guid BarracaId,
    string CodigoAcesso,
    string LinkCliente,
    string? ClienteNome,
    string? ClienteTelefone,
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
    bool LocalizacaoEnviada,
    DateTime? EncerramentoSolicitadoEm,
    List<AluguelPublicoItemResponse> Itens);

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
