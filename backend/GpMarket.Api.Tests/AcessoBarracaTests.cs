using System.Reflection;
using GpMarket.Api.Controllers;
using GpMarket.Api.Models;
using GpMarket.Api.Seguranca;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;
using Microsoft.AspNetCore.Mvc;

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

    [Fact]
    public void Toda_acao_de_dono_tem_AcessoBarraca()
    {
        Type[] controllers = [typeof(BarracaItensController), typeof(AlugueisController),
            typeof(DispositivosController), typeof(BarracasController)];

        foreach (var c in controllers)
            foreach (var m in Actions(c))
            {
                if (c == typeof(BarracasController) && m.Name == nameof(BarracasController.Listar)) continue;
                var attr = m.GetCustomAttribute<AcessoBarracaAttribute>();
                Assert.True(attr is not null, $"{c.Name}.{m.Name} sem [AcessoBarraca]");
            }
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

    private static Barraca Nova(string nome, Guid donoId) => new()
    {
        Id = Guid.NewGuid(), Nome = nome, Praia = "P", Cidade = "C", Estado = "SP",
        DonoId = donoId, Ativa = true
    };
}
