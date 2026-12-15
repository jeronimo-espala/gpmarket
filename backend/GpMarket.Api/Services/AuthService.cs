using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

public class AuthService(IUsuarioRepository repo, TimeProvider relogio) : IAuthService
{
    private static readonly TimeSpan Validade = TimeSpan.FromDays(90);
    private static readonly TimeSpan IntervaloRenovacao = TimeSpan.FromHours(1);
    // Usuário de mentira para gastar o mesmo tempo de hash quando o login não existe ou está inativo.
    private static readonly Lazy<Usuario> UsuarioFalso = new(() =>
    {
        var u = new Usuario();
        u.SenhaHash = Senhas.HashSenha(u, Senhas.NovoToken());
        return u;
    });
    private const string FalhaLogin = "Usuário ou senha inválidos.";

    public async Task<Resultado<LoginResponse>> EntrarAsync(LoginRequest r)
    {
        var login = (r.Usuario ?? "").Trim().ToLowerInvariant();
        var usuario = await repo.ObterPorLoginAsync(login);
        var senhaConfere = Senhas.Confere(usuario ?? UsuarioFalso.Value, r.Senha ?? "");
        if (usuario is null || !usuario.Ativo || !senhaConfere)
            return Resultado<LoginResponse>.Erro(TipoFalha.NaoAutorizado, FalhaLogin);

        var agora = relogio.GetUtcNow().UtcDateTime;
        var token = Senhas.NovoToken();
        await repo.AdicionarSessaoAsync(new Sessao
        {
            Id = Guid.NewGuid(),
            UsuarioId = usuario.Id,
            TokenHash = Senhas.HashToken(token),
            CriadoEm = agora,
            ExpiraEm = agora + Validade,
            UltimoUsoEm = agora,
        });

        return Resultado<LoginResponse>.Ok(new LoginResponse(token, ParaResposta(usuario)));
    }

    public async Task<Usuario?> ValidarSessaoAsync(string token)
    {
        var sessao = await repo.ObterSessaoPorHashAsync(Senhas.HashToken(token));
        var agora = relogio.GetUtcNow().UtcDateTime;
        if (sessao?.Usuario is not { Ativo: true } usuario || sessao.ExpiraEm <= agora)
            return null;

        // Renova no máximo uma vez por hora para não escrever no banco a cada requisição.
        if (agora - sessao.UltimoUsoEm >= IntervaloRenovacao)
        {
            sessao.UltimoUsoEm = agora;
            sessao.ExpiraEm = agora + Validade;
            await repo.SalvarAsync();
        }
        return usuario;
    }

    public async Task<Resultado<UsuarioLogadoResponse>> ObterLogadoAsync(Guid usuarioId)
    {
        var usuario = await repo.ObterPorIdAsync(usuarioId);
        return usuario is { Ativo: true }
            ? Resultado<UsuarioLogadoResponse>.Ok(ParaResposta(usuario))
            : Resultado<UsuarioLogadoResponse>.Erro(TipoFalha.NaoAutorizado, "Sessão inválida.");
    }

    public Task SairAsync(string token) => repo.RemoverSessaoAsync(Senhas.HashToken(token));

    public async Task<Resultado<bool>> TrocarSenhaAsync(Guid usuarioId, string tokenAtual, TrocarSenhaRequest r)
    {
        var usuario = await repo.ObterPorIdAsync(usuarioId);
        if (usuario is null || !Senhas.Confere(usuario, r.SenhaAtual ?? ""))
            return Resultado<bool>.Erro(TipoFalha.Invalido, "Senha atual incorreta.");

        var problema = Senhas.Problema(r.NovaSenha, usuario.Login);
        if (problema is not null)
            return Resultado<bool>.Erro(TipoFalha.Invalido, problema);

        usuario.SenhaHash = Senhas.HashSenha(usuario, r.NovaSenha);
        usuario.AtualizadoEm = relogio.GetUtcNow().UtcDateTime;
        await repo.SalvarAsync();
        await repo.RemoverSessoesAsync(usuario.Id, Senhas.HashToken(tokenAtual));
        return Resultado<bool>.Ok(true);
    }

    private static UsuarioLogadoResponse ParaResposta(Usuario u) =>
        new(u.Id, u.Nome, u.Login, EnumTextos.PapelUsuario[u.Papel]);
}
