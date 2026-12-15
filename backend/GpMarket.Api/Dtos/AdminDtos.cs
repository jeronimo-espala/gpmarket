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

/// <summary>
/// Os dados da barraca ficam em <see cref="BarracaRequest"/> (única fonte das validações, Pix incluso);
/// aqui só entram dono e ajudantes. JSON: { "barraca": {...}, "donoId": "...", "ajudanteIds": [...] }.
/// </summary>
public record BarracaAdminRequest(
    [Required] BarracaRequest Barraca,
    [Required] Guid DonoId,
    [Required] List<Guid> AjudanteIds,
    bool? LocalizacaoCliente = null); // nulo: ao criar fica desligada; ao atualizar mantém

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
    bool LocalizacaoCliente,
    DateTime CriadoEm,
    DateTime AtualizadoEm,
    UsuarioResumo Dono,
    List<UsuarioResumo> Ajudantes);
