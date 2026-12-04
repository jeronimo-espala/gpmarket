using System.ComponentModel.DataAnnotations;

namespace GpMarket.Api.Dtos;

public record BarracaResponse(
    Guid Id,
    string Nome,
    string? Descricao,
    string? Telefone,
    string Praia,
    string Cidade,
    string Estado,
    double? Latitude,
    double? Longitude,
    bool Ativa,
    DateTime CriadoEm,
    DateTime AtualizadoEm);

public record BarracaRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Nome,
    [StringLength(500)] string? Descricao,
    [StringLength(20)] string? Telefone,
    [Required, StringLength(120)] string Praia,
    [Required, StringLength(120)] string Cidade,
    [Required, StringLength(2, MinimumLength = 2)] string Estado,
    [Range(-90, 90)] double? Latitude,
    [Range(-180, 180)] double? Longitude,
    bool Ativa = true);
