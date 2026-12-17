using System.ComponentModel.DataAnnotations;
using GpMarket.Api.Services;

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
    string? PixTipoChave,
    string? PixChave,
    bool Ativa,
    string Modo,
    DateTime CriadoEm,
    DateTime AtualizadoEm,
    string MeuPapel);

public record TrocarModoRequest([Required] string Modo);

public record BarracaRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Nome,
    [StringLength(500)] string? Descricao,
    [StringLength(20)] string? Telefone,
    [Required, StringLength(120)] string Praia,
    [Required, StringLength(120)] string Cidade,
    [Required, StringLength(2, MinimumLength = 2)] string Estado,
    [Range(-90, 90)] double? Latitude,
    [Range(-180, 180)] double? Longitude,
    string? PixTipoChave,
    [StringLength(100)] string? PixChave,
    bool Ativa = true) : IValidatableObject
{
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        var erro = ChavePix.Validar(PixTipoChave, PixChave);
        if (erro is not null) yield return new ValidationResult(erro, [nameof(PixChave)]);
    }
}
