using GpMarket.Api.Dtos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace GpMarket.Api.Tests;

/// <summary>Roda a validação do próprio MVC (a mesma dos controllers), que enxerga os atributos dos records.</summary>
public class AdminValidacaoTests
{
    private static ModelStateDictionary Validar(object modelo)
    {
        var provider = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        var ctx = new ActionContext(new DefaultHttpContext { RequestServices = provider }, new RouteData(), new Microsoft.AspNetCore.Mvc.Abstractions.ActionDescriptor());
        var state = ctx.ModelState;
        provider.GetRequiredService<IObjectModelValidator>().Validate(ctx, null, "", modelo);
        return state;
    }

    private static BarracaAdminRequest Req(BarracaRequest b) => new(b, Guid.NewGuid(), []);

    private static BarracaRequest Boa(string nome = "Barraca X", string estado = "SP", double? lat = null,
        string? tipoPix = null, string? chave = null) =>
        new(nome, null, null, "Praia", "Santos", estado, lat, null, tipoPix, chave);

    [Fact]
    public void Barraca_valida_passa() => Assert.True(Validar(Req(Boa())).IsValid);

    [Theory]
    [InlineData("S", "SP", null)]      // nome curto
    [InlineData("Barraca X", "SPX", null)] // estado grande
    [InlineData("Barraca X", "S", null)]
    [InlineData("Barraca X", "SP", 999.0)] // latitude fora da faixa
    public void Admin_barraca_recusa_o_que_BarracaRequest_recusa(string nome, string estado, double? lat)
    {
        Assert.False(Validar(Boa(nome, estado, lat)).IsValid);
        Assert.False(Validar(Req(Boa(nome, estado, lat))).IsValid);
    }

    [Fact]
    public void Admin_barraca_valida_pix()
    {
        Assert.False(Validar(Req(Boa(tipoPix: "cpf", chave: "123"))).IsValid);
    }
}
