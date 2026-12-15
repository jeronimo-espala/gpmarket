using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class UsuarioAdminServiceTests
{
    private const string Senha = "Guarda-Sol#2026";
    private const string CpfValido = "529.982.247-25";
    private const string OutroCpf = "111.444.777-35";

    private readonly FakeUsuarioRepository usuarios = new();
    private readonly FakeBarracaRepository barracas = new();
    private readonly FakeDispositivoRepository dispositivos = new();
    private readonly FakeTimeProvider relogio = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private UsuarioAdminService Service => new(usuarios, barracas, dispositivos, relogio);

    private static UsuarioAdminRequest Req(
        string usuario = "ana", string papel = "dono", string? cpf = CpfValido, string? telefone = "11999990000",
        string? email = "ana@exemplo.com", bool ativo = true, string? senha = Senha, string nome = "Ana") =>
        new(nome, usuario, papel, cpf, telefone, email, ativo, senha);

    [Theory]
    [InlineData("cpf")]
    [InlineData("telefone")]
    [InlineData("email")]
    public async Task Criar_dono_sem_cpf_telefone_ou_email_e_Invalido(string campo)
    {
        foreach (var papel in new[] { "dono", "ajudante" })
        {
            var req = campo switch
            {
                "cpf" => Req(papel: papel, cpf: null),
                "telefone" => Req(papel: papel, telefone: " "),
                _ => Req(papel: papel, email: null),
            };

            var r = await Service.CriarAsync(req);

            Assert.Equal(TipoFalha.Invalido, r.Falha);
        }
        Assert.Empty(usuarios.Usuarios);
    }

    [Fact]
    public async Task Criar_admin_sem_cpf_e_valido()
    {
        var r = await Service.CriarAsync(Req(usuario: "chefe", papel: "admin", cpf: null, telefone: null, email: null));

        Assert.True(r.Sucesso);
        Assert.Equal("admin", r.Valor!.Papel);
    }

    [Fact]
    public async Task Criar_com_cpf_invalido_e_Invalido()
    {
        var r = await Service.CriarAsync(Req(cpf: "123.456.789-00"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
    }

    [Fact]
    public async Task Criar_com_usuario_ou_cpf_repetido_e_Conflito()
    {
        Assert.True((await Service.CriarAsync(Req(usuario: "joao"))).Sucesso);

        var mesmoUsuario = await Service.CriarAsync(Req(usuario: "Joao", cpf: OutroCpf));
        var mesmoCpf = await Service.CriarAsync(Req(usuario: "maria", cpf: "529.982.247-25"));

        Assert.Equal(TipoFalha.Conflito, mesmoUsuario.Falha);
        Assert.Equal(TipoFalha.Conflito, mesmoCpf.Falha);
        Assert.Single(usuarios.Usuarios);
    }

    [Fact]
    public async Task Criar_com_usuario_com_caractere_proibido_e_Invalido()
    {
        var r = await Service.CriarAsync(Req(usuario: "joão silva"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
    }

    [Fact]
    public async Task Criar_grava_usuario_minusculo_cpf_so_digitos_e_senha_com_hash()
    {
        var r = await Service.CriarAsync(Req(usuario: "  Ana.Silva  "));

        Assert.True(r.Sucesso);
        var u = Assert.Single(usuarios.Usuarios);
        Assert.Equal("ana.silva", u.Login);
        Assert.Equal("52998224725", u.Cpf);
        Assert.NotEqual(Senha, u.SenhaHash);
        Assert.True(Senhas.Confere(u, Senha));
        Assert.Equal(PapelUsuario.Dono, u.Papel);
        Assert.Equal(relogio.GetUtcNow().UtcDateTime, u.CriadoEm);
        Assert.Equal(u.Id, r.Valor!.Id);
        Assert.Equal("ana.silva", r.Valor.Usuario);
    }

    [Fact]
    public async Task Criar_com_ativo_false_grava_inativo()
    {
        var r = await Service.CriarAsync(Req(ativo: false));

        Assert.True(r.Sucesso);
        Assert.False(Assert.Single(usuarios.Usuarios).Ativo);
    }

    [Fact]
    public async Task Criar_e_redefinir_com_senha_fraca_e_Invalido()
    {
        var criar = await Service.CriarAsync(Req(senha: "senha12345678"));
        Assert.Equal(TipoFalha.Invalido, criar.Falha);
        Assert.Empty(usuarios.Usuarios);

        var u = usuarios.NovoUsuario("beto", Senha);
        var redefinir = await Service.RedefinirSenhaAsync(u.Id, new RedefinirSenhaRequest("senha12345678"));
        Assert.Equal(TipoFalha.Invalido, redefinir.Falha);
        Assert.True(Senhas.Confere(u, Senha));
    }

    [Fact]
    public async Task Desativar_derruba_sessoes_e_dispositivos()
    {
        var u = usuarios.NovoUsuario("beto", Senha);
        u.Cpf = CpfValido; u.Telefone = "11999990000"; u.Email = "b@x.com";
        usuarios.Sessoes.Add(new Sessao { Id = Guid.NewGuid(), UsuarioId = u.Id, TokenHash = "h1" });
        var barraca = dispositivos.NovaBarraca("t1");
        dispositivos.Dispositivos[0].UsuarioId = u.Id;

        var r = await Service.AtualizarAsync(u.Id, Req(usuario: "beto", ativo: false, senha: null));

        Assert.True(r.Sucesso);
        Assert.False(u.Ativo);
        Assert.Empty(usuarios.Sessoes);
        Assert.Empty(dispositivos.Dispositivos);
    }

    [Fact]
    public async Task Atualizar_sem_desativar_nao_derruba_sessoes()
    {
        var u = usuarios.NovoUsuario("beto", Senha);
        usuarios.Sessoes.Add(new Sessao { Id = Guid.NewGuid(), UsuarioId = u.Id, TokenHash = "h1" });

        var r = await Service.AtualizarAsync(u.Id, Req(usuario: "beto", nome: "Beto Novo", senha: null));

        Assert.True(r.Sucesso);
        Assert.Equal("Beto Novo", u.Nome);
        Assert.Single(usuarios.Sessoes);
    }

    [Fact]
    public async Task Redefinir_senha_derruba_sessoes_e_dispositivos()
    {
        var u = usuarios.NovoUsuario("beto", Senha);
        usuarios.Sessoes.Add(new Sessao { Id = Guid.NewGuid(), UsuarioId = u.Id, TokenHash = "h1" });
        dispositivos.NovaBarraca("t1");
        dispositivos.Dispositivos[0].UsuarioId = u.Id;

        var r = await Service.RedefinirSenhaAsync(u.Id, new RedefinirSenhaRequest("Outra-Senha#2027"));

        Assert.True(r.Sucesso);
        Assert.True(Senhas.Confere(u, "Outra-Senha#2027"));
        Assert.Empty(usuarios.Sessoes);
        Assert.Empty(dispositivos.Dispositivos);
    }

    [Fact]
    public async Task Desativar_dono_com_barracas_e_Conflito()
    {
        var u = usuarios.NovoUsuario("beto", Senha);
        barracas.Barracas.Add(new Barraca { Id = Guid.NewGuid(), Nome = "Y", DonoId = u.Id });

        var r = await Service.AtualizarAsync(u.Id, Req(usuario: "beto", ativo: false, senha: null));

        Assert.Equal(TipoFalha.Conflito, r.Falha);
        Assert.Equal("Troque o dono das barracas dele antes de desativar.", r.Mensagem);
        Assert.True(u.Ativo);
    }

    [Fact]
    public async Task Mudar_papel_de_quem_esta_vinculado_a_barraca_e_Conflito()
    {
        var dono = usuarios.NovoUsuario("beto", Senha);
        var ajudante = usuarios.NovoUsuario("caio", Senha, papel: PapelUsuario.Ajudante);
        barracas.Barracas.Add(new Barraca
        {
            Id = Guid.NewGuid(), Nome = "Y", DonoId = dono.Id,
            Ajudantes = [new BarracaAjudante { UsuarioId = ajudante.Id }],
        });

        var rDono = await Service.AtualizarAsync(dono.Id, Req(usuario: "beto", papel: "ajudante", senha: null));
        var rAjudante = await Service.AtualizarAsync(ajudante.Id, Req(usuario: "caio", papel: "dono", senha: null));

        Assert.Equal(TipoFalha.Conflito, rDono.Falha);
        Assert.Equal(TipoFalha.Conflito, rAjudante.Falha);
        Assert.Equal(PapelUsuario.Dono, dono.Papel);
        Assert.Equal(PapelUsuario.Ajudante, ajudante.Papel);
    }

    [Fact]
    public async Task Obter_inexistente_e_NaoEncontrado()
    {
        var r = await Service.ObterAsync(Guid.NewGuid());

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
    }
}
