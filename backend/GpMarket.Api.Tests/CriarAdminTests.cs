using GpMarket.Api.Comandos;
using GpMarket.Api.Models;

namespace GpMarket.Api.Tests;

public class CriarAdminTests
{
    [Theory]
    [InlineData("ab")] [InlineData("com espaco")] [InlineData("Maiusculo")] [InlineData("acentuação")]
    public void Recusa_login_fora_do_formato(string login) =>
        Assert.NotNull(CriarAdmin.ProblemaDoLogin(login, null));

    [Fact]
    public void Aceita_login_novo_valido() => Assert.Null(CriarAdmin.ProblemaDoLogin("admin.novo", null));

    [Fact]
    public void Admin_existente_pode_ter_senha_redefinida() =>
        Assert.Null(CriarAdmin.ProblemaDoLogin("admin", new Usuario { Papel = PapelUsuario.Admin }));

    [Theory]
    [InlineData(PapelUsuario.Dono)] [InlineData(PapelUsuario.Ajudante)]
    public void Recusa_converter_dono_ou_ajudante(PapelUsuario papel)
    {
        var msg = CriarAdmin.ProblemaDoLogin("joao", new Usuario { Papel = papel });
        Assert.Contains("já existe", msg);
    }
}
