using System.ComponentModel.DataAnnotations;

namespace GpMarket.Api.Dtos;

/// <summary>Senha só é obrigatória ao criar; ao editar é ignorada (use a rota de senha).</summary>
public record UsuarioAdminRequest(
    [Required, StringLength(120, MinimumLength = 2)] string Nome,
    [Required, StringLength(60)] string Usuario,
    [Required] string Papel,
    [StringLength(20)] string? Cpf,
    [StringLength(20)] string? Telefone,
    [StringLength(254)] string? Email,
    bool Ativo,
    [StringLength(128)] string? Senha);

public record UsuarioAdminResponse(
    Guid Id,
    string Nome,
    string Usuario,
    string Papel,
    string? Cpf,
    string? Telefone,
    string? Email,
    bool Ativo,
    DateTime CriadoEm);

public record RedefinirSenhaRequest([Required, StringLength(128)] string NovaSenha);

public record UsuarioResumo(Guid Id, string Nome, string Usuario);

/// <summary>Mesmos campos (e a mesma validação) de <see cref="BarracaRequest"/>, mais dono e ajudantes.</summary>
public record BarracaAdminRequest(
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
    Guid DonoId,
    List<Guid> AjudanteIds,
    bool Ativa = true)
    : BarracaRequest(Nome, Descricao, Telefone, Praia, Cidade, Estado, Latitude, Longitude, PixTipoChave, PixChave, Ativa);

public record BarracaAdminResponse(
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
    DateTime CriadoEm,
    DateTime AtualizadoEm,
    UsuarioResumo Dono,
    List<UsuarioResumo> Ajudantes);
