using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class DispositivoServiceTests
{
    private const string Token = "ExponentPushToken[abc123]";
    private readonly FakeDispositivoRepository repo = new();
    private DispositivoService Service => new(repo);

    [Fact]
    public async Task Registrar_token_novo_grava_com_barraca_e_plataforma()
    {
        var barraca = repo.NovaBarraca();

        var r = await Service.RegistrarAsync(barraca, new RegistrarDispositivoRequest(Token, "android"));

        Assert.True(r.Sucesso);
        var d = Assert.Single(repo.Dispositivos);
        Assert.Equal(barraca, d.BarracaId);
        Assert.Equal(Token, d.TokenPush);
        Assert.Equal(PlataformaDispositivo.Android, d.Plataforma);
    }

    [Fact]
    public async Task Registrar_token_existente_em_outra_barraca_muda_a_barraca()
    {
        var antiga = repo.NovaBarraca(Token);
        var nova = repo.NovaBarraca();

        var r = await Service.RegistrarAsync(nova, new RegistrarDispositivoRequest(Token, "ios"));

        Assert.True(r.Sucesso);
        Assert.Empty(await repo.ListarTokensAsync(antiga));
        Assert.Equal([Token], await repo.ListarTokensAsync(nova));
        Assert.Equal(PlataformaDispositivo.Ios, Assert.Single(repo.Dispositivos).Plataforma);
    }

    [Fact]
    public async Task Registrar_mesmo_token_duas_vezes_nao_duplica()
    {
        var barraca = repo.NovaBarraca();

        await Service.RegistrarAsync(barraca, new RegistrarDispositivoRequest(Token, "android"));
        await Service.RegistrarAsync(barraca, new RegistrarDispositivoRequest(Token, "android"));

        Assert.Single(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_em_barraca_inexistente_retorna_NaoEncontrado()
    {
        var r = await Service.RegistrarAsync(Guid.NewGuid(), new RegistrarDispositivoRequest(Token, "android"));

        Assert.Equal(TipoFalha.NaoEncontrado, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_com_plataforma_desconhecida_retorna_Invalido()
    {
        var barraca = repo.NovaBarraca();

        var r = await Service.RegistrarAsync(barraca, new RegistrarDispositivoRequest(Token, "windows"));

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

        var r = await Service.RegistrarAsync(barraca, new RegistrarDispositivoRequest(token, "android"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }

    [Fact]
    public async Task Registrar_com_token_longo_demais_retorna_Invalido()
    {
        var barraca = repo.NovaBarraca();
        var token = $"ExponentPushToken[{new string('a', 300)}]";

        var r = await Service.RegistrarAsync(barraca, new RegistrarDispositivoRequest(token, "android"));

        Assert.Equal(TipoFalha.Invalido, r.Falha);
        Assert.Empty(repo.Dispositivos);
    }
}
