using System.Reflection;
using System.Security.Claims;
using GpMarket.Api.Controllers;
using GpMarket.Api.Models;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using GpMarket.Api.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;

namespace GpMarket.Api.Tests;

public class AcessoBarracaTests
{
    [Theory]
    [InlineData(null, false, 404)] [InlineData(null, true, 404)]
    [InlineData(PapelNaBarraca.Ajudante, true, 403)]
    public void Decidir_bloqueia(PapelNaBarraca? papel, bool soDono, int status) =>
        Assert.Equal(status, AcessoBarracaAttribute.Decidir(papel, soDono).status);

    [Theory]
    [InlineData(PapelNaBarraca.Ajudante, false)] [InlineData(PapelNaBarraca.Dono, true)] [InlineData(PapelNaBarraca.Dono, false)]
    public void Decidir_libera(PapelNaBarraca papel, bool soDono) =>
        Assert.Null(AcessoBarracaAttribute.Decidir(papel, soDono).status);

    private static IEnumerable<MethodInfo> Actions(Type controller) =>
        controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes().Any(a => a is Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute));

    private static bool Isenta(Type c, MethodInfo m) =>
        c.GetCustomAttribute<AllowAnonymousAttribute>() is not null
        || c.GetCustomAttribute<AuthorizeAttribute>()?.Roles == "admin"
        || c == typeof(AuthController)
        || (c == typeof(BarracasController) && m.Name == nameof(BarracasController.Listar))
        || (c == typeof(PainelController) && m.Name == nameof(PainelController.Barracas)); // lista só as do próprio dono

    private static string Rota(Type c, MethodInfo m) =>
        (c.GetCustomAttribute<RouteAttribute>()?.Template ?? "") + "/" +
        (m.GetCustomAttributes().OfType<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().First().Template ?? "");

    [Fact]
    public void Toda_acao_de_barraca_tem_AcessoBarraca_com_parametro_na_rota()
    {
        var controllers = typeof(AcessoBarracaAttribute).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t));
        var vistas = 0;

        foreach (var c in controllers)
            foreach (var m in Actions(c))
            {
                if (Isenta(c, m)) continue;
                vistas++;
                var attr = m.GetCustomAttribute<AcessoBarracaAttribute>();
                Assert.True(attr is not null, $"{c.Name}.{m.Name} sem [AcessoBarraca]");
                Assert.True(Rota(c, m).Contains("{" + attr!.Parametro),
                    $"{c.Name}.{m.Name}: rota '{Rota(c, m)}' não tem {{{attr.Parametro}}}");
            }
        Assert.True(vistas > 0);
    }

    [Fact]
    public void Painel_so_para_dono()
    {
        Assert.Equal("dono", typeof(PainelController).GetCustomAttribute<AuthorizeAttribute>()?.Roles);
        foreach (var nome in new[] { nameof(PainelController.Hoje), nameof(PainelController.Financeiro), nameof(PainelController.FinanceiroCsv) })
            Assert.True(typeof(PainelController).GetMethod(nome)!.GetCustomAttribute<AcessoBarracaAttribute>()?.SoDono, nome);
    }

    [Fact]
    public void Atualizar_barraca_exige_soDono() =>
        Assert.True(typeof(BarracasController).GetMethod(nameof(BarracasController.Atualizar))!
            .GetCustomAttribute<AcessoBarracaAttribute>()!.SoDono);

    [Fact]
    public void Trocar_modo_exige_soDono() =>
        Assert.True(typeof(BarracasController).GetMethod(nameof(BarracasController.TrocarModo))!
            .GetCustomAttribute<AcessoBarracaAttribute>()!.SoDono);

    private class FakeAcesso : IAcessoBarracaRepository
    {
        public Guid Barraca = Guid.NewGuid();
        public Guid Item = Guid.NewGuid(), Preco = Guid.NewGuid(), Aluguel = Guid.NewGuid();
        public Guid Dono = Guid.NewGuid(), Ajudante = Guid.NewGuid();

        public Task<Guid?> BarracaDoItemAsync(Guid id) => Task.FromResult<Guid?>(id == Item ? Barraca : null);
        public Task<Guid?> BarracaDoPrecoAsync(Guid id) => Task.FromResult<Guid?>(id == Preco ? Barraca : null);
        public Task<Guid?> BarracaDoAluguelAsync(Guid id) => Task.FromResult<Guid?>(id == Aluguel ? Barraca : null);
        public Task<PapelNaBarraca?> PapelAsync(Guid u, Guid b) => Task.FromResult<PapelNaBarraca?>(
            b != Barraca ? null : u == Dono ? PapelNaBarraca.Dono : u == Ajudante ? PapelNaBarraca.Ajudante : null);
    }

    private static async Task<(int? status, bool passou)> Rodar(
        FakeAcesso fake, OrigemBarraca origem, Guid idRota, Guid usuario, bool soDono)
    {
        var filtro = new AcessoBarracaAttribute.AcessoBarracaFilter(fake, origem, "id", soDono);
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, usuario.ToString())], "teste"))
        };
        var rota = new RouteData();
        rota.Values["id"] = idRota.ToString();
        var ac = new ActionContext(http, rota, new ActionDescriptor());
        var ctx = new ActionExecutingContext(ac, [], new Dictionary<string, object?>(), new object());
        var passou = false;
        await filtro.OnActionExecutionAsync(ctx, () =>
        {
            passou = true;
            return Task.FromResult(new ActionExecutedContext(ac, [], new object()));
        });
        return ((ctx.Result as ObjectResult)?.StatusCode, passou);
    }

    [Theory]
    [InlineData(OrigemBarraca.Item)] [InlineData(OrigemBarraca.Preco)] [InlineData(OrigemBarraca.Aluguel)]
    public async Task Filtro_por_origem_dono_ajudante_e_estranho(OrigemBarraca origem)
    {
        var f = new FakeAcesso();
        var id = origem switch { OrigemBarraca.Item => f.Item, OrigemBarraca.Preco => f.Preco, _ => f.Aluguel };

        Assert.Equal((null, true), await Rodar(f, origem, id, f.Dono, soDono: true));
        Assert.Equal((null, true), await Rodar(f, origem, id, f.Ajudante, soDono: false));
        Assert.Equal((403, false), await Rodar(f, origem, id, f.Ajudante, soDono: true));
        Assert.Equal((404, false), await Rodar(f, origem, id, Guid.NewGuid(), soDono: false));
        Assert.Equal((404, false), await Rodar(f, origem, Guid.NewGuid(), f.Dono, soDono: false));
    }

    [Fact]
    public async Task Filtro_por_barraca_estranho_leva_404()
    {
        var f = new FakeAcesso();
        Assert.Equal((null, true), await Rodar(f, OrigemBarraca.Barraca, f.Barraca, f.Dono, soDono: true));
        Assert.Equal((404, false), await Rodar(f, OrigemBarraca.Barraca, f.Barraca, Guid.NewGuid(), soDono: false));
    }

    [Fact]
    public void Trocar_senha_tem_limite_por_usuario()
    {
        var m = typeof(AuthController).GetMethod(nameof(AuthController.TrocarSenha))!;
        Assert.Equal(SegurancaPublica.PoliticaTrocaSenha,
            m.GetCustomAttribute<Microsoft.AspNetCore.RateLimiting.EnableRateLimitingAttribute>()?.PolicyName);

        var id = Guid.NewGuid();
        var logado = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id.ToString())], "t"))
        };
        Assert.Equal("u:" + id, SegurancaPublica.ChaveUsuarioOuIp(logado));
        Assert.StartsWith("ip:", SegurancaPublica.ChaveUsuarioOuIp(new DefaultHttpContext()));
    }

    [Fact]
    public void Acao_de_item_ou_preco_que_nao_e_GET_exige_soDono()
    {
        foreach (var m in Actions(typeof(BarracaItensController)))
        {
            if (m.GetCustomAttribute<HttpGetAttribute>() is not null) continue;
            Assert.True(m.GetCustomAttribute<AcessoBarracaAttribute>()?.SoDono == true,
                $"{m.Name} deveria ser soDono");
        }
    }

    [Fact]
    public async Task Listar_traz_so_barracas_do_usuario_com_meu_papel()
    {
        var eu = Guid.NewGuid();
        var outro = Guid.NewGuid();
        var repo = new FakeBarracaRepository();
        repo.Barracas.Add(Nova("A", eu));
        var comoAjudante = Nova("B", outro);
        comoAjudante.Ajudantes.Add(new BarracaAjudante { BarracaId = comoAjudante.Id, UsuarioId = eu });
        repo.Barracas.Add(comoAjudante);
        repo.Barracas.Add(Nova("C", outro));

        var lista = await new BarracaService(repo).ListarAsync(eu, null, false);

        Assert.Equal(2, lista.Count);
        Assert.Equal("dono", lista.Single(b => b.Nome == "A").MeuPapel);
        Assert.Equal("ajudante", lista.Single(b => b.Nome == "B").MeuPapel);
    }

    [Fact]
    public async Task Atualizar_nao_troca_o_dono()
    {
        var dono = Guid.NewGuid();
        var repo = new FakeBarracaRepository();
        var b = Nova("A", dono);
        repo.Barracas.Add(b);

        var r = await new BarracaService(repo).AtualizarAsync(b.Id,
            new Api.Dtos.BarracaRequest("Novo nome", null, null, "Praia", "Cidade", "SP", null, null, null, null),
            PapelNaBarraca.Dono);

        Assert.Equal("Novo nome", r!.Nome);
        Assert.Equal(dono, b.DonoId);
    }

    [Fact]
    public async Task Atualizar_pelo_dono_nao_muda_o_modo()
    {
        var repo = new FakeBarracaRepository();
        var b = Nova("A", Guid.NewGuid());
        b.Modo = ModoPraia.Tranquila;
        repo.Barracas.Add(b);

        var r = await new BarracaService(repo).AtualizarAsync(b.Id,
            new Api.Dtos.BarracaRequest("Novo nome", null, null, "Praia", "Cidade", "SP", null, null, null, null),
            PapelNaBarraca.Dono);

        Assert.Equal(ModoPraia.Tranquila, b.Modo);
        Assert.Equal("tranquila", r!.Modo);
    }

    private static Barraca Nova(string nome, Guid donoId) => new()
    {
        Id = Guid.NewGuid(), Nome = nome, Praia = "P", Cidade = "C", Estado = "SP",
        DonoId = donoId, Ativa = true
    };
}
