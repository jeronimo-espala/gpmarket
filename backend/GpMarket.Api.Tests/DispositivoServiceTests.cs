using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class DispositivoServiceTests
{
    private const string Token = "ExponentPushToken[abc123]";
    private static readonly Guid Usuario = Guid.NewGuid();
    private readonly FakeDispositivoRepository repo = new();
    private DispositivoService Service => new(repo);

    [Fact]
    public async Task Registrar_token_novo_grava_com_barraca_e_plataforma()
    {
        var barraca = repo.NovaBarraca();

        var r = await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(Token, "android"));

        Assert.True(r.Sucesso);
        var d = Assert.Single(repo.Dispositivos);
        Assert.Equal(barraca, d.BarracaId);
        Assert.Equal(Token, d.TokenPush);
        Assert.Equal(Usuario, d.UsuarioId);
        Assert.Equal(PlataformaDispositivo.Android, d.Plataforma);
    }

    [Fact]
    public async Task Registrar_mesmo_token_em_duas_barracas_recebe_das_duas()
    {
        var a = repo.NovaBarraca();
        var b = repo.NovaBarraca();

        await Service.RegistrarAsync(a, Usuario, new RegistrarDispositivoRequest(Token, "android"));
        await Service.RegistrarAsync(b, Usuario, new RegistrarDispositivoRequest(Token, "android"));

        Assert.Equal([Token], await repo.ListarTokensAsync(a));
        Assert.Equal([Token], await repo.ListarTokensAsync(b));
        Assert.Equal(2, repo.Dispositivos.Count);
    }

    [Fact]
    public async Task Registrar_mesmo_token_na_mesma_barraca_atualiza_usuario()
    {
        var barraca = repo.NovaBarraca();
        var outro = Guid.NewGuid();

        await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(Token, "android"));
        await Service.RegistrarAsync(barraca, outro, new RegistrarDispositivoRequest(Token, "android"));

        Assert.Equal(outro, Assert.Single(repo.Dispositivos).UsuarioId);
    }

    [Fact]
    public async Task RemoverToken_apaga_todas_as_linhas_do_token()
    {
        var a = repo.NovaBarraca();
        var b = repo.NovaBarraca();
        await Service.RegistrarAsync(a, Usuario, new RegistrarDispositivoRequest(Token, "android"));
        await Service.RegistrarAsync(b, Usuario, new RegistrarDispositivoRequest(Token, "android"));

        await Service.RemoverTokenAsync(Token);

        Assert.Empty(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_mesmo_token_duas_vezes_nao_duplica()
    {
        var barraca = repo.NovaBarraca();

        await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(Token, "android"));
        await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(Token, "android"));

        Assert.Single(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_em_barraca_inexistente_retorna_NaoEncontrado()
    {
        var r = await Service.RegistrarAsync(Guid.NewGuid(), Usuario, new RegistrarDispositivoRequest(Token, "android"));

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_com_plataforma_desconhecida_retorna_Invalido()
    {
        var barraca = repo.NovaBarraca();

        var r = await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(Token, "windows"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("ExponentPushToken[sem-fechar")]
    public async Task Registrar_com_token_fora_do_formato_retorna_Invalido(string token)
    {
        var barraca = repo.NovaBarraca();

        var r = await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(token, "android"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_com_token_longo_demais_retorna_Invalido()
    {
        var barraca = repo.NovaBarraca();
        var token = $"ExponentPushToken[{new string('a', 300)}]";

        var r = await Service.RegistrarAsync(barraca, Usuario, new RegistrarDispositivoRequest(token, "android"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }
}
