using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

public class BarracaService(IBarracaRepository repository) : IBarracaService
{
    public async Task<List<BarracaResponse>> ListarAsync(string? busca, bool apenasAtivas)
    {
        var barracas = await repository.ListarAsync(busca, apenasAtivas);
        return barracas.Select(ToResponse).ToList();
    }

    public async Task<BarracaResponse?> ObterAsync(Guid id)
    {
        var barraca = await repository.ObterPorIdAsync(id);
        return barraca is null ? null : ToResponse(barraca);
    }

    public async Task<BarracaResponse> CriarAsync(BarracaRequest request)
    {
        var agora = DateTime.UtcNow;
        var barraca = new Barraca { Id = Guid.NewGuid(), CriadoEm = agora };
        Aplicar(barraca, request, agora);

        await repository.AdicionarAsync(barraca);
        return ToResponse(barraca);
    }

    public async Task<BarracaResponse?> AtualizarAsync(Guid id, BarracaRequest request)
    {
        var barraca = await repository.ObterPorIdAsync(id);
        if (barraca is null) return null;

        Aplicar(barraca, request, DateTime.UtcNow);
        await repository.AtualizarAsync(barraca);
        return ToResponse(barraca);
    }

    public async Task<bool> ExcluirAsync(Guid id)
    {
        var barraca = await repository.ObterPorIdAsync(id);
        if (barraca is null) return false;

        await repository.RemoverAsync(barraca);
        return true;
    }

    // Regras de negócio / normalização dos dados
    private static void Aplicar(Barraca b, BarracaRequest r, DateTime agora)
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

    private static BarracaResponse ToResponse(Barraca b) => new(
        b.Id, b.Nome, b.Descricao, b.Telefone, b.Praia, b.Cidade, b.Estado,
        b.Latitude, b.Longitude,
        b.PixTipoChave is { } tipo ? EnumTextos.TipoChavePix[tipo] : null, b.PixChave,
        b.Ativa, b.CriadoEm, b.AtualizadoEm);
}
