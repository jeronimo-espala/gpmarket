using GpMarket.Api.Models;
using GpMarket.Api.Services;

namespace GpMarket.Api.Tests;

public class SenhasTests
{
    [Fact]
    public void HashToken_e_sha256_hex_de_64_chars_e_estavel()
    {
        var t = Senhas.NovoToken();
        Assert.Equal(64, Senhas.HashToken(t).Length);
        Assert.Equal(Senhas.HashToken(t), Senhas.HashToken(t));
        Assert.NotEqual(t, Senhas.NovoToken());
    }

    [Theory]
    [InlineData("Curto#1a")]
    [InlineData("semmaiuscula#123")]
    [InlineData("SEMMINUSCULA#123")]
    [InlineData("SemNumero#abcdef")]
    [InlineData("SemEspecial12345")]
    [InlineData("Joao#Praia2026x")]
    public void Problema_aponta_senha_fraca(string senha) => Assert.NotNull(Senhas.Problema(senha, "joao"));

    [Fact]
    public void Problema_aceita_senha_forte() => Assert.Null(Senhas.Problema("Guarda-Sol#2026", "joao"));

    [Fact]
    public void Problema_com_login_vazio_nao_reprova_por_causa_do_login() =>
        Assert.Null(Senhas.Problema("Guarda-Sol#2026", ""));

    [Fact]
    public void Problema_recusa_mais_de_128() =>
        Assert.NotNull(Senhas.Problema("Aa1#" + new string('x', 125), "joao"));

    [Fact]
    public void Senha_confere_so_com_a_senha_certa()
    {
        var u = new Usuario();
        u.SenhaHash = Senhas.HashSenha(u, "Guarda-Sol#2026");
        Assert.True(Senhas.Confere(u, "Guarda-Sol#2026"));
        Assert.False(Senhas.Confere(u, "Guarda-Sol#2027"));
    }
}
