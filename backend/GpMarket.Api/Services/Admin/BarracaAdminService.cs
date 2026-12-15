using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

public class BarracaAdminService(
    IBarracaRepository repo, IUsuarioRepository usuarios, IDispositivoRepository dispositivos, TimeProvider relogio)
    : IBarracaAdminService
{
    public async Task<List<BarracaAdminResponse>> ListarAsync(string? busca) =>
        (await repo.ListarTodasAsync(busca)).Select(ToResponse).ToList();

    public async Task<Resultado<BarracaAdminResponse>> ObterAsync(Guid id)
    {
        var b = await repo.ObterCompletaAsync(id);
        return b is null ? NaoEncontrada() : Resultado<BarracaAdminResponse>.Ok(ToResponse(b));
    }

    public async Task<Resultado<BarracaAdminResponse>> CriarAsync(BarracaAdminRequest r)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        var barraca = new Barraca { Id = Guid.NewGuid(), CriadoEm = agora };

        var erro = await DefinirPessoasAsync(barraca, r, agora);
        if (erro is not null) return Resultado<BarracaAdminResponse>.Erro(TipoFalha.Invalido, erro);

        BarracaService.Aplicar(barraca, r.Barraca, agora);
        barraca.LocalizacaoCliente = r.LocalizacaoCliente ?? false;
        await repo.AdicionarAsync(barraca);
        return Resultado<BarracaAdminResponse>.Ok(ToResponse(barraca));
    }

    public async Task<Resultado<BarracaAdminResponse>> AtualizarAsync(Guid id, BarracaAdminRequest r)
    {
        var barraca = await repo.ObterCompletaAsync(id);
        if (barraca is null) return NaoEncontrada();

        var donoAntigo = barraca.DonoId;
        var ajudantesAntigos = barraca.Ajudantes.Select(a => a.UsuarioId).ToList();
        var agora = relogio.GetUtcNow().UtcDateTime;

        var erro = await DefinirPessoasAsync(barraca, r, agora);
        if (erro is not null) return Resultado<BarracaAdminResponse>.Erro(TipoFalha.Invalido, erro);

        BarracaService.Aplicar(barraca, r.Barraca, agora);
        if (r.LocalizacaoCliente is { } localizacao) barraca.LocalizacaoCliente = localizacao;
        await repo.SalvarAsync();

        // Quem saiu da barraca deixa de receber os avisos dela.
        var novos = barraca.Ajudantes.Select(a => a.UsuarioId).ToHashSet();
        foreach (var removido in ajudantesAntigos.Where(a => !novos.Contains(a)))
            await dispositivos.RemoverDoUsuarioAsync(removido, barraca.Id);
        if (donoAntigo != barraca.DonoId)
            await dispositivos.RemoverDoUsuarioAsync(donoAntigo, barraca.Id);

        return Resultado<BarracaAdminResponse>.Ok(ToResponse(barraca));
    }

    public async Task<Resultado<bool>> ExcluirAsync(Guid id)
    {
        var barraca = await repo.ObterPorIdAsync(id);
        if (barraca is null) return Resultado<bool>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");
        await repo.RemoverAsync(barraca);
        return Resultado<bool>.Ok(true);
    }

    /// <summary>Confere dono e ajudantes e ajusta a barraca (ainda sem salvar). Devolve a mensagem de erro, se houver.</summary>
    private async Task<string?> DefinirPessoasAsync(Barraca barraca, BarracaAdminRequest r, DateTime agora)
    {
        var dono = await usuarios.ObterPorIdAsync(r.DonoId);
        if (dono is not { Ativo: true, Papel: PapelUsuario.Dono })
            return "O dono precisa ser um usuário ativo com papel de dono.";

        var ids = (r.AjudanteIds ?? []).Distinct().ToList();
        var jaVinculados = barraca.Ajudantes.Select(a => a.UsuarioId).ToHashSet();
        var ajudantes = new List<Usuario>();
        foreach (var id in ids)
        {
            var a = await usuarios.ObterPorIdAsync(id);
            if (a is not { Papel: PapelUsuario.Ajudante } || (!a.Ativo && !jaVinculados.Contains(id)))
                return "Cada ajudante precisa ser um usuário ativo com papel de ajudante.";
            ajudantes.Add(a);
        }

        barraca.DonoId = dono.Id;
        barraca.Dono = dono;
        barraca.Ajudantes.RemoveAll(a => !ids.Contains(a.UsuarioId));
        foreach (var a in ajudantes.Where(a => !jaVinculados.Contains(a.Id)))
            barraca.Ajudantes.Add(new BarracaAjudante { BarracaId = barraca.Id, UsuarioId = a.Id, Usuario = a, CriadoEm = agora });
        return null;
    }

    private static Resultado<BarracaAdminResponse> NaoEncontrada() =>
        Resultado<BarracaAdminResponse>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

    private static UsuarioResumo Resumo(Usuario u) => new(u.Id, u.Nome, u.Login);

    private static BarracaAdminResponse ToResponse(Barraca b) => new(
        b.Id, b.Nome, b.Descricao, b.Telefone, b.Praia, b.Cidade, b.Estado, b.Latitude, b.Longitude,
        b.PixTipoChave is { } tipo ? EnumTextos.TipoChavePix[tipo] : null, b.PixChave,
        b.Ativa, b.LocalizacaoCliente, b.CriadoEm, b.AtualizadoEm,
        Resumo(b.Dono!),
        b.Ajudantes.Where(a => a.Usuario is not null).Select(a => Resumo(a.Usuario!)).OrderBy(a => a.Nome).ToList());
}
