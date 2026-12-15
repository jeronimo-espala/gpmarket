using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

public partial class UsuarioAdminService(
    IUsuarioRepository repo, IBarracaRepository barracas, IDispositivoRepository dispositivos, TimeProvider relogio)
    : IUsuarioAdminService
{
    [GeneratedRegex("^[a-z0-9._-]{3,60}$")]
    private static partial Regex LoginValido();

    /// <summary>Regra única do login (já aparado e em minúsculas); usada também pelo comando criar-admin.</summary>
    public static bool LoginAceito(string login) => LoginValido().IsMatch(login);

    public const string MensagemLoginInvalido =
        "O usuário deve ter de 3 a 60 caracteres, só letras minúsculas sem acento, números, ponto, hífen ou sublinhado.";

    public async Task<Resultado<List<UsuarioAdminResponse>>> ListarAsync(string? papel, string? busca)
    {
        PapelUsuario? filtro = null;
        if (!string.IsNullOrWhiteSpace(papel))
        {
            if (!TentarPapel(papel, out var p))
                return Resultado<List<UsuarioAdminResponse>>.Erro(TipoFalha.Invalido, "Papel inválido.");
            filtro = p;
        }
        var lista = await repo.ListarAsync(filtro, busca);
        return Resultado<List<UsuarioAdminResponse>>.Ok(lista.Select(ToResponse).ToList());
    }

    public async Task<Resultado<UsuarioAdminResponse>> ObterAsync(Guid id)
    {
        var u = await repo.ObterPorIdAsync(id);
        return u is null ? NaoEncontrado() : Resultado<UsuarioAdminResponse>.Ok(ToResponse(u));
    }

    public async Task<Resultado<UsuarioAdminResponse>> CriarAsync(UsuarioAdminRequest r)
    {
        var dados = Validar(r);
        if (dados.Erro is not null) return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Invalido, dados.Erro);

        var problemaSenha = Senhas.Problema(r.Senha ?? "", dados.Login);
        if (problemaSenha is not null) return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Invalido, problemaSenha);

        var conflito = await ConflitoAsync(dados, null);
        if (conflito is not null) return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Conflito, conflito);

        var agora = relogio.GetUtcNow().UtcDateTime;
        var u = new Usuario { Id = Guid.NewGuid(), CriadoEm = agora };
        Aplicar(u, r, dados, agora);
        u.SenhaHash = Senhas.HashSenha(u, r.Senha!);
        await repo.AdicionarAsync(u);
        return Resultado<UsuarioAdminResponse>.Ok(ToResponse(u));
    }

    public async Task<Resultado<UsuarioAdminResponse>> AtualizarAsync(Guid id, UsuarioAdminRequest r)
    {
        var u = await repo.ObterPorIdAsync(id);
        if (u is null) return NaoEncontrado();

        var dados = Validar(r);
        if (dados.Erro is not null) return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Invalido, dados.Erro);

        var conflito = await ConflitoAsync(dados, u.Id);
        if (conflito is not null) return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Conflito, conflito);

        if (dados.Papel != u.Papel && await barracas.EstaVinculadoAsync(u.Id))
            return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Conflito,
                "Tire essa pessoa das barracas antes de mudar o papel dela.");

        var desativando = u.Ativo && !r.Ativo;
        if (desativando && u.Papel == PapelUsuario.Dono && await barracas.TemComoDonoAsync(u.Id))
            return Resultado<UsuarioAdminResponse>.Erro(TipoFalha.Conflito,
                "Troque o dono das barracas dele antes de desativar.");

        Aplicar(u, r, dados, relogio.GetUtcNow().UtcDateTime);
        await repo.SalvarAsync();
        if (desativando) await DerrubarAcessosAsync(u.Id);
        return Resultado<UsuarioAdminResponse>.Ok(ToResponse(u));
    }

    public async Task<Resultado<bool>> RedefinirSenhaAsync(Guid id, RedefinirSenhaRequest r)
    {
        var u = await repo.ObterPorIdAsync(id);
        if (u is null) return Resultado<bool>.Erro(TipoFalha.NaoEncontrado, "Usuário não encontrado.");

        var problema = Senhas.Problema(r.NovaSenha, u.Login);
        if (problema is not null) return Resultado<bool>.Erro(TipoFalha.Invalido, problema);

        u.SenhaHash = Senhas.HashSenha(u, r.NovaSenha);
        u.AtualizadoEm = relogio.GetUtcNow().UtcDateTime;
        await repo.SalvarAsync();
        await DerrubarAcessosAsync(u.Id);
        return Resultado<bool>.Ok(true);
    }

    private async Task DerrubarAcessosAsync(Guid usuarioId)
    {
        await repo.RemoverSessoesAsync(usuarioId);
        await dispositivos.RemoverDoUsuarioAsync(usuarioId);
    }

    private async Task<string?> ConflitoAsync(DadosValidos d, Guid? idAtual)
    {
        var porLogin = await repo.ObterPorLoginAsync(d.Login);
        if (porLogin is not null && porLogin.Id != idAtual) return "Já existe um usuário com esse login.";
        if (d.Cpf is not null)
        {
            var porCpf = await repo.ObterPorCpfAsync(d.Cpf);
            if (porCpf is not null && porCpf.Id != idAtual) return "Já existe um usuário com esse CPF.";
        }
        return null;
    }

    private record DadosValidos(string? Erro, string Login, PapelUsuario Papel, string? Cpf);

    private static DadosValidos Validar(UsuarioAdminRequest r)
    {
        static DadosValidos Falha(string erro) => new(erro, "", default, null);

        var login = (r.Usuario ?? "").Trim().ToLowerInvariant();
        if (!LoginValido().IsMatch(login))
            return Falha(MensagemLoginInvalido);
        if (string.IsNullOrWhiteSpace(r.Nome) || r.Nome.Trim().Length is < 2 or > 120)
            return Falha("O nome deve ter de 2 a 120 caracteres.");
        if (!TentarPapel(r.Papel, out var papel)) return Falha("Papel inválido.");

        string? cpf = null;
        if (!string.IsNullOrWhiteSpace(r.Cpf))
        {
            cpf = Cpf.Normalizar(r.Cpf);
            if (cpf is null) return Falha("CPF inválido.");
        }
        if (!string.IsNullOrWhiteSpace(r.Email) &&
            (r.Email.Trim().Length > 254 || !new EmailAddressAttribute().IsValid(r.Email.Trim())))
            return Falha("E-mail inválido.");
        if (r.Telefone is { } t && t.Trim().Length > 20) return Falha("Telefone muito longo.");

        if (papel != PapelUsuario.Admin &&
            (cpf is null || string.IsNullOrWhiteSpace(r.Telefone) || string.IsNullOrWhiteSpace(r.Email)))
            return Falha("CPF, telefone e e-mail são obrigatórios para dono e ajudante.");

        return new(null, login, papel, cpf);
    }

    private static void Aplicar(Usuario u, UsuarioAdminRequest r, DadosValidos d, DateTime agora)
    {
        u.Nome = r.Nome.Trim();
        u.Login = d.Login;
        u.Papel = d.Papel;
        u.Cpf = d.Cpf;
        u.Telefone = string.IsNullOrWhiteSpace(r.Telefone) ? null : r.Telefone.Trim();
        u.Email = string.IsNullOrWhiteSpace(r.Email) ? null : r.Email.Trim();
        u.Ativo = r.Ativo;
        u.AtualizadoEm = agora;
    }

    private static bool TentarPapel(string? texto, out PapelUsuario papel)
    {
        var achado = EnumTextos.PapelUsuario.Where(p => p.Value == texto?.Trim().ToLowerInvariant()).ToList();
        papel = achado.Count == 1 ? achado[0].Key : default;
        return achado.Count == 1;
    }

    private static Resultado<UsuarioAdminResponse> NaoEncontrado() =>
        Resultado<UsuarioAdminResponse>.Erro(TipoFalha.NaoEncontrado, "Usuário não encontrado.");

    private static UsuarioAdminResponse ToResponse(Usuario u) => new(
        u.Id, u.Nome, u.Login, EnumTextos.PapelUsuario[u.Papel], u.Cpf, u.Telefone, u.Email, u.Ativo, u.CriadoEm);
}
