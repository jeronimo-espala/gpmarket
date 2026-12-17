using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;
using GpMarket.Api.Seguranca;

namespace GpMarket.Api.Services;

public class BarracaService(IBarracaRepository repository) : IBarracaService
{
    public async Task<List<BarracaResponse>> ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas)
    {
        var barracas = await repository.ListarAsync(usuarioId, busca, apenasAtivas);
        return barracas
            .Select(b => ToResponse(b, b.DonoId == usuarioId ? PapelNaBarraca.Dono : PapelNaBarraca.Ajudante))
            .ToList();
    }

    public async Task<BarracaResponse?> ObterAsync(Guid id, PapelNaBarraca papel)
    {
        var barraca = await repository.ObterPorIdAsync(id);
        return barraca is null ? null : ToResponse(barraca, papel);
    }

    // Nunca mexe em DonoId: trocar o dono é coisa do admin.
    public async Task<BarracaResponse?> AtualizarAsync(Guid id, BarracaRequest request, PapelNaBarraca papel)
    {
        var barraca = await repository.ObterPorIdAsync(id);
        if (barraca is null) return null;

        Aplicar(barraca, request, DateTime.UtcNow);
        await repository.AtualizarAsync(barraca);
        return ToResponse(barraca, papel);
    }

    public async Task<Resultado<BarracaResponse>> TrocarModoAsync(Guid id, string modo, PapelNaBarraca papel)
    {
        var escolhido = EnumTextos.ModoPraia.Where(p => p.Value == (modo ?? "").Trim().ToLowerInvariant())
            .Select(p => (ModoPraia?)p.Key).FirstOrDefault();
        if (escolhido is null)
            return Resultado<BarracaResponse>.Erro(TipoFalha.Invalido, "Modo inválido. Use lotada ou tranquila.");

        var barraca = await repository.ObterPorIdAsync(id);
        if (barraca is null)
            return Resultado<BarracaResponse>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        barraca.Modo = escolhido.Value;
        barraca.AtualizadoEm = DateTime.UtcNow;
        await repository.AtualizarAsync(barraca);
        return Resultado<BarracaResponse>.Ok(ToResponse(barraca, papel));
    }

    // Regras de negócio / normalização dos dados
    internal static void Aplicar(Barraca b, BarracaRequest r, DateTime agora)
    {
        b.Nome = r.Nome.Trim();
        b.Descricao = string.IsNullOrWhiteSpace(r.Descricao) ? null : r.Descricao.Trim();
        b.Telefone = string.IsNullOrWhiteSpace(r.Telefone) ? null : r.Telefone.Trim();
        b.Praia = r.Praia.Trim();
        b.Cidade = r.Cidade.Trim();
        b.Estado = r.Estado.Trim().ToUpperInvariant();
        b.Latitude = r.Latitude;
        b.Longitude = r.Longitude;
        (b.PixTipoChave, b.PixChave) = ChavePix.Normalizar(r.PixTipoChave, r.PixChave);
        b.Ativa = r.Ativa;
        b.AtualizadoEm = agora;
    }

    private static BarracaResponse ToResponse(Barraca b, PapelNaBarraca papel) => new(
        b.Id, b.Nome, b.Descricao, b.Telefone, b.Praia, b.Cidade, b.Estado,
        b.Latitude, b.Longitude,
        b.PixTipoChave is { } tipo ? EnumTextos.TipoChavePix[tipo] : null, b.PixChave,
        b.Ativa, EnumTextos.ModoPraia[b.Modo], b.CriadoEm, b.AtualizadoEm,
        papel == PapelNaBarraca.Dono ? "dono" : "ajudante");
}
