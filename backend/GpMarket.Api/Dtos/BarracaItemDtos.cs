using System.ComponentModel.DataAnnotations;

namespace GpMarket.Api.Dtos;

public record BarracaItemRequest(
    [Required, StringLength(60, MinimumLength = 1)] string Nome,
    [Required, Range(0, 100000)] int? QuantidadeTotal,
    bool Ativo = true);

public record BarracaItemResponse(
    Guid Id,
    Guid BarracaId,
    string Nome,
    int QuantidadeTotal,
    int ReposicaoHoje,
    bool Ativo,
    DateTime CriadoEm,
    DateTime AtualizadoEm,
    List<BarracaPrecoResponse> Precos);

/// <summary>Reposição do dia: positivo repõe, negativo retira. Nunca 0.</summary>
public record ReposicaoRequest([Required, Range(-100000, 100000)] int? Quantidade);

/// <param name="Modalidade">'hora', 'diaria' ou 'periodo'.</param>
/// <param name="DuracaoHoras">Obrigatória em 'periodo'; vazia nas outras.</param>
public record BarracaPrecoRequest(
    [Required] string Modalidade,
    [Range(1, 24 * 30)] int? DuracaoHoras,
    [Required, Range(typeof(decimal), "0", "99999999")] decimal? Valor,
    bool Ativo = true);

public record BarracaPrecoResponse(
    Guid Id,
    Guid BarracaItemId,
    string Modalidade,
    int? DuracaoHoras,
    decimal Valor,
    bool Ativo,
    DateTime CriadoEm,
    DateTime AtualizadoEm);
