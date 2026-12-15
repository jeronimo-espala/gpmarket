using GpMarket.Api.Models;
using GpMarket.Api.Repositories;
using GpMarket.Api.Services;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Repositório de usuários e sessões em memória.</summary>
public class FakeUsuarioRepository : IUsuarioRepository
{
    public List<Usuario> Usuarios { get; } = [];
    public List<Sessao> Sessoes { get; } = [];

    public Task<Usuario?> ObterPorLoginAsync(string login) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Login.ToLower() == login.ToLower()));

    public Task<Usuario?> ObterPorIdAsync(Guid id) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Id == id));

    public Task<Usuario?> ObterPorCpfAsync(string cpf) =>
        Task.FromResult(Usuarios.FirstOrDefault(u => u.Cpf == cpf));

    public Task<List<Usuario>> ListarAsync(PapelUsuario? papel, string? busca) =>
        Task.FromResult(Usuarios
            .Where(u => papel is null || u.Papel == papel)
            .Where(u => string.IsNullOrWhiteSpace(busca) ||
                        u.Nome.Contains(busca, StringComparison.OrdinalIgnoreCase) ||
                        u.Login.Contains(busca, StringComparison.OrdinalIgnoreCase))
            .OrderBy(u => u.Nome)
            .ToList());

    public Task AdicionarAsync(Usuario usuario)
    {
        Usuarios.Add(usuario);
        return Task.CompletedTask;
    }

    public Task<Sessao?> ObterSessaoPorHashAsync(string tokenHash)
    {
        var s = Sessoes.FirstOrDefault(x => x.TokenHash == tokenHash);
        if (s is not null) s.Usuario = Usuarios.FirstOrDefault(u => u.Id == s.UsuarioId);
        return Task.FromResult(s);
    }

    public Task AdicionarSessaoAsync(Sessao s)
    {
        Sessoes.Add(s);
        return Task.CompletedTask;
    }

    public Task RemoverSessaoAsync(string tokenHash)
    {
        Sessoes.RemoveAll(s => s.TokenHash == tokenHash);
        return Task.CompletedTask;
    }

    public Task RemoverSessoesAsync(Guid usuarioId, string? excetoTokenHash = null)
    {
        Sessoes.RemoveAll(s => s.UsuarioId == usuarioId && s.TokenHash != excetoTokenHash);
        return Task.CompletedTask;
    }

    public int Salvamentos { get; private set; }

    public Task SalvarAsync()
    {
        Salvamentos++;
        return Task.CompletedTask;
    }

    public Usuario NovoUsuario(string login, string senha, bool ativo = true, PapelUsuario papel = PapelUsuario.Dono)
    {
        var u = new Usuario
        {
            Id = Guid.NewGuid(), Nome = "Fulano", Login = login, Papel = papel, Ativo = ativo,
        };
        u.SenhaHash = Senhas.HashSenha(u, senha);
        Usuarios.Add(u);
        return u;
    }
}
