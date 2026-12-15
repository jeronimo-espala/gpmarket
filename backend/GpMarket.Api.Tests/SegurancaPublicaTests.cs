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

    [Theory]
    [InlineData("/api/barracas")]
    [InlineData("/api/auth/login")]
    [InlineData("/api/publico/alugueis/x")]
    public void Rotas_de_api_recebem_protecao_e_csp_de_api(string caminho)
    {
        var p = new PathString(caminho);
        Assert.True(SegurancaPublica.AplicaProtecao(p));
        Assert.Equal("default-src 'none'; frame-ancestors 'none'", SegurancaPublica.CspDaRota(p));
    }

    [Theory]
    [InlineData("/a/abc")]
    [InlineData("/cliente/app.js")]
    [InlineData("/admin")]
    [InlineData("/painel")]
    [InlineData("/painel/painel.js")]
    public void Paginas_recebem_csp_de_pagina(string caminho)
    {
        var p = new PathString(caminho);
        Assert.True(SegurancaPublica.AplicaProtecao(p));
        Assert.Contains("script-src 'self'", SegurancaPublica.CspDaRota(p));
    }

    [Fact]
    public void Swagger_nao_recebe_protecao_nem_csp()
    {
        var p = new PathString("/swagger/index.html");
        Assert.False(SegurancaPublica.AplicaProtecao(p));
        Assert.Null(SegurancaPublica.CspDaRota(p));
    }
}
