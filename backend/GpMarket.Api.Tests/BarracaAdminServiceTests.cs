using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Services;
using GpMarket.Api.Tests.Fakes;

namespace GpMarket.Api.Tests;

public class BarracaAdminServiceTests
{
    private readonly FakeUsuarioRepository usuarios = new();
    private readonly FakeBarracaRepository barracas = new();
    private readonly FakeDispositivoRepository dispositivos = new();
    private readonly FakeTimeProvider relogio = new(new DateTimeOffset(2026, 1, 1, 12, 0, 0, TimeSpan.Zero));
    private BarracaAdminService Service => new(barracas, usuarios, dispositivos, relogio);

    private Usuario Dono(string login = "ana", bool ativo = true) => usuarios.NovoUsuario(login, "x", ativo, PapelUsuario.Dono);
    private Usuario Ajudante(string login, bool ativo = true) => usuarios.NovoUsuario(login, "x", ativo, PapelUsuario.Ajudante);

    private static BarracaAdminRequest Req(Guid donoId, params Guid[] ajudantes) =>
        new(new("Barraca X", null, null, "Praia", "Santos", "sp", null, null, null, null), donoId, [.. ajudantes]);

    private static BarracaAdminRequest ReqLocalizacao(Guid donoId, bool? localizacao) =>
        Req(donoId) with { LocalizacaoCliente = localizacao };

    [Fact]
    public async Task Criar_admin_sem_campo_nasce_desligada()
    {
        var r = await Service.CriarAsync(ReqLocalizacao(Dono().Id, null));

        Assert.False(r.Valor!.LocalizacaoCliente);
        Assert.False(Assert.Single(barracas.Barracas).LocalizacaoCliente);
    }

    [Fact]
    public async Task Criar_admin_com_campo_true_liga()
    {
        var r = await Service.CriarAsync(ReqLocalizacao(Dono().Id, true));

        Assert.True(r.Valor!.LocalizacaoCliente);
    }

    [Fact]
    public async Task Atualizar_admin_sem_campo_mantem_localizacao()
    {
        var dono = Dono();
        var id = (await Service.CriarAsync(ReqLocalizacao(dono.Id, true))).Valor!.Id;

        var r = await Service.AtualizarAsync(id, ReqLocalizacao(dono.Id, null));

        Assert.True(r.Valor!.LocalizacaoCliente);
    }

    [Fact]
    public async Task Atualizar_admin_com_false_desliga()
    {
        var dono = Dono();
        var id = (await Service.CriarAsync(ReqLocalizacao(dono.Id, true))).Valor!.Id;

        var r = await Service.AtualizarAsync(id, ReqLocalizacao(dono.Id, false));

        Assert.False(r.Valor!.LocalizacaoCliente);
    }

    [Fact]
    public async Task Criar_grava_barraca_normalizada_com_dono_e_ajudantes()
    {
        var dono = Dono();
        var a = Ajudante("caio");

        var r = await Service.CriarAsync(Req(dono.Id, a.Id));

        Assert.True(r.Sucesso);
        var b = Assert.Single(barracas.Barracas);
        Assert.Equal("SP", b.Estado);
        Assert.Equal(dono.Id, b.DonoId);
        Assert.Equal(a.Id, Assert.Single(b.Ajudantes).UsuarioId);
        Assert.Equal("ana", r.Valor!.Dono.Usuario);
        Assert.Equal("caio", Assert.Single(r.Valor.Ajudantes).Usuario);
    }

    [Fact]
    public async Task Criar_com_dono_que_nao_e_dono_ou_esta_inativo_e_Invalido()
    {
        var ajudante = Ajudante("caio");
        var inativo = Dono("zeca", ativo: false);

        Assert.Equal(TipoFalha.Invalido, (await Service.CriarAsync(Req(ajudante.Id))).Falha);
        Assert.Equal(TipoFalha.Invalido, (await Service.CriarAsync(Req(inativo.Id))).Falha);
        Assert.Equal(TipoFalha.Invalido, (await Service.CriarAsync(Req(Guid.NewGuid()))).Falha);
        Assert.Empty(barracas.Barracas);
    }

    [Fact]
    public async Task Criar_com_ajudante_que_nao_e_ajudante_ou_esta_inativo_e_Invalido()
    {
        var dono = Dono();
        var outroDono = Dono("beto");
        var inativo = Ajudante("caio", ativo: false);

        Assert.Equal(TipoFalha.Invalido, (await Service.CriarAsync(Req(dono.Id, outroDono.Id))).Falha);
        Assert.Equal(TipoFalha.Invalido, (await Service.CriarAsync(Req(dono.Id, inativo.Id))).Falha);
        Assert.Equal(TipoFalha.Invalido, (await Service.CriarAsync(Req(dono.Id, Guid.NewGuid()))).Falha);
        Assert.Empty(barracas.Barracas);
    }

    [Fact]
    public async Task Editar_troca_ajudantes()
    {
        var dono = Dono();
        var a = Ajudante("aa"); var b = Ajudante("bb"); var c = Ajudante("cc");
        var criada = (await Service.CriarAsync(Req(dono.Id, a.Id, b.Id))).Valor!;

        var r = await Service.AtualizarAsync(criada.Id, Req(dono.Id, b.Id, c.Id));

        Assert.True(r.Sucesso);
        var ids = barracas.Barracas.Single().Ajudantes.Select(x => x.UsuarioId).ToHashSet();
        Assert.Equal([b.Id, c.Id], ids.OrderBy(x => x == b.Id ? 0 : 1));
        Assert.Equal(2, r.Valor!.Ajudantes.Count);
    }

    [Fact]
    public async Task Editar_mantem_ajudante_ja_vinculado_mesmo_inativo()
    {
        var dono = Dono();
        var a = Ajudante("aa");
        var criada = (await Service.CriarAsync(Req(dono.Id, a.Id))).Valor!;
        a.Ativo = false;

        var r = await Service.AtualizarAsync(criada.Id, Req(dono.Id, a.Id));

        Assert.True(r.Sucesso);
        Assert.Single(barracas.Barracas.Single().Ajudantes);
    }

    [Fact]
    public async Task Remover_ajudante_apaga_dispositivos_dele_na_barraca()
    {
        var dono = Dono();
        var a = Ajudante("aa"); var b = Ajudante("bb");
        var criada = (await Service.CriarAsync(Req(dono.Id, a.Id, b.Id))).Valor!;
        var outra = dispositivos.NovaBarraca("tA-outra", "tB");
        dispositivos.Dispositivos.AddRange([
            new BarracaDispositivo { Id = Guid.NewGuid(), BarracaId = criada.Id, UsuarioId = a.Id, TokenPush = "tA" },
            new BarracaDispositivo { Id = Guid.NewGuid(), BarracaId = criada.Id, UsuarioId = b.Id, TokenPush = "tB" },
        ]);
        dispositivos.Dispositivos[0].UsuarioId = a.Id; // tA-outra, em outra barraca

        await Service.AtualizarAsync(criada.Id, Req(dono.Id, b.Id));

        Assert.DoesNotContain(dispositivos.Dispositivos, d => d.BarracaId == criada.Id && d.UsuarioId == a.Id);
        Assert.Contains(dispositivos.Dispositivos, d => d.BarracaId == outra && d.UsuarioId == a.Id);
        Assert.Contains(dispositivos.Dispositivos, d => d.BarracaId == criada.Id && d.UsuarioId == b.Id);
    }

    [Fact]
    public async Task Trocar_dono_apaga_dispositivos_do_dono_antigo_na_barraca()
    {
        var antigo = Dono("ana"); var novo = Dono("beto");
        var criada = (await Service.CriarAsync(Req(antigo.Id))).Valor!;
        dispositivos.Dispositivos.Add(new BarracaDispositivo { Id = Guid.NewGuid(), BarracaId = criada.Id, UsuarioId = antigo.Id, TokenPush = "t1" });

        var r = await Service.AtualizarAsync(criada.Id, Req(novo.Id));

        Assert.True(r.Sucesso);
        Assert.Equal(novo.Id, barracas.Barracas.Single().DonoId);
        Assert.Empty(dispositivos.Dispositivos);
    }

    [Fact]
    public async Task Excluir_remove_a_barraca_e_inexistente_e_NaoEncontrado()
    {
        var dono = Dono();
        var criada = (await Service.CriarAsync(Req(dono.Id))).Valor!;

        Assert.True((await Service.ExcluirAsync(criada.Id)).Sucesso);
        Assert.Empty(barracas.Barracas);
        Assert.Equal(TipoFalha.NaoEncontrado, (await Service.ExcluirAsync(criada.Id)).Falha);
    }
}
