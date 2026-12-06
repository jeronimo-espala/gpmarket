using GpMarket.Api.Dtos;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class AuthServiceTests
{
    private const string Senha = "Senha-Forte-123";
    private readonly FakeUsuarioRepository repo = new();
    private readonly FakeTimeProvider relogio = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private AuthService Service => new(repo, relogio);

    private async Task<string> Logar(string login = "joao", string senha = Senha)
    {
        var r = await Service.EntrarAsync(new LoginRequest(login, senha));
        Assert.True(r.Sucesso);
        return r.Valor!.Token;
    }

    [Fact]
    public async Task Login_certo_devolve_token_e_grava_so_o_hash()
    {
        repo.NovoUsuario("joao", Senha);

        var r = await Service.EntrarAsync(new LoginRequest("joao", Senha));

        Assert.True(r.Sucesso);
        Assert.DoesNotContain(repo.Sessoes, s => s.TokenHash == r.Valor!.Token);
        var sessao = Assert.Single(repo.Sessoes, s => s.TokenHash == Senhas.HashToken(r.Valor!.Token));
        Assert.Equal(relogio.GetUtcNow().UtcDateTime.AddDays(90), sessao.ExpiraEm);
        Assert.Equal("dono", r.Valor!.Usuario.Papel);
    }

    [Fact]
    public async Task Login_ignora_maiusculas_e_espacos()
    {
        repo.NovoUsuario("joao", Senha);

        var r = await Service.EntrarAsync(new LoginRequest(" Joao ", Senha));

        Assert.True(r.Sucesso);
    }

    [Fact]
    public async Task Login_senha_errada_usuario_inexistente_e_inativo_dao_a_mesma_falha()
    {
        repo.NovoUsuario("joao", Senha);
        repo.NovoUsuario("maria", Senha, ativo: false);

        var resultados = new[]
        {
            await Service.EntrarAsync(new LoginRequest("joao", "Errada-Errada-1")),
            await Service.EntrarAsync(new LoginRequest("ninguem", Senha)),
            await Service.EntrarAsync(new LoginRequest("maria", Senha)),
        };

        foreach (var r in resultados)
        {
            Assert.Equal(TipoFalha.NaoAutorizado, r.Falha);
            Assert.Equal("Usuário ou senha inválidos.", r.Mensagem);
        }
    }

    [Fact]
    public async Task Validar_sessao_vencida_retorna_null()
    {
        repo.NovoUsuario("joao", Senha);
        var token = await Logar();

        relogio.Avancar(TimeSpan.FromDays(91));

        Assert.Null(await Service.ValidarSessaoAsync(token));
    }

    [Fact]
    public async Task Validar_sessao_de_usuario_inativo_retorna_null()
    {
        var u = repo.NovoUsuario("joao", Senha);
        var token = await Logar();

        u.Ativo = false;

        Assert.Null(await Service.ValidarSessaoAsync(token));
    }

    [Fact]
    public async Task Validar_renova_validade_so_depois_de_uma_hora()
    {
        repo.NovoUsuario("joao", Senha);
        var token = await Logar();
        var original = repo.Sessoes.Single().ExpiraEm;

        relogio.Avancar(TimeSpan.FromMinutes(30));
        Assert.NotNull(await Service.ValidarSessaoAsync(token));
        Assert.Equal(original, repo.Sessoes.Single().ExpiraEm);
        Assert.Equal(0, repo.Salvamentos);

        relogio.Avancar(TimeSpan.FromMinutes(31));
        Assert.NotNull(await Service.ValidarSessaoAsync(token));
        Assert.Equal(relogio.GetUtcNow().UtcDateTime.AddDays(90), repo.Sessoes.Single().ExpiraEm);
        Assert.Equal(1, repo.Salvamentos);
    }

    [Fact]
    public async Task Sair_apaga_a_sessao()
    {
        repo.NovoUsuario("joao", Senha);
        var token = await Logar();

        await Service.SairAsync(token);

        Assert.Null(await Service.ValidarSessaoAsync(token));
    }

    [Fact]
    public async Task Trocar_senha_exige_senha_atual_e_senha_forte()
    {
        var u = repo.NovoUsuario("joao", Senha);
        var token = await Logar();

        var errada = await Service.TrocarSenhaAsync(u.Id, token, new TrocarSenhaRequest("Errada-Errada-1", "Nova-Senha-456"));
        var fraca = await Service.TrocarSenhaAsync(u.Id, token, new TrocarSenhaRequest(Senha, "semespecial1234A"));

        Assert.Equal(TipoFalha.Invalido, errada.Falha);
        Assert.Equal(TipoFalha.Invalido, fraca.Falha);
        Assert.Equal(Senhas.Problema("semespecial1234A", "joao"), fraca.Mensagem);
    }

    [Fact]
    public async Task Trocar_senha_derruba_as_outras_sessoes_e_mantem_a_atual()
    {
        var u = repo.NovoUsuario("joao", Senha);
        var primeiro = await Logar();
        var segundo = await Logar();

        var r = await Service.TrocarSenhaAsync(u.Id, primeiro, new TrocarSenhaRequest(Senha, "Nova-Senha-456"));

        Assert.True(r.Sucesso);
        Assert.Null(await Service.ValidarSessaoAsync(segundo));
        Assert.NotNull(await Service.ValidarSessaoAsync(primeiro));
        Assert.True(Senhas.Confere(u, "Nova-Senha-456"));
        Assert.Equal(1, repo.Salvamentos);
    }
}
