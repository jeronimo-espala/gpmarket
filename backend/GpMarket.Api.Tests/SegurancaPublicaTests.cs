using GpMarket.Api.Seguranca;
using Microsoft.AspNetCore.Http;

namespace GpMarket.Api.Tests;

public class SegurancaPublicaTests
{
    [Fact]
    public void Swagger_vindo_de_proxy_continua_bloqueado() =>
        Assert.True(SegurancaPublica.BloqueiaVindoDeFora(new PathString("/swagger/index.html")));

    [Theory]
    [InlineData("/api/barracas")]
    [InlineData("/api/auth/login")]
    [InlineData("/admin")]
    public void Api_do_dono_vinda_de_proxy_passa(string caminho) =>
        Assert.False(SegurancaPublica.BloqueiaVindoDeFora(new PathString(caminho)));
}
