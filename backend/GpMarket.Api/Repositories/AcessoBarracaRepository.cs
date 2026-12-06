using GpMarket.Api.Data;
using GpMarket.Api.Seguranca;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

public class AcessoBarracaRepository(AppDbContext db) : IAcessoBarracaRepository
{
    public Task<Guid?> BarracaDoItemAsync(Guid itemId) =>
        db.BarracaItens.AsNoTracking().Where(i => i.Id == itemId)
            .Select(i => (Guid?)i.BarracaId).FirstOrDefaultAsync();

    public Task<Guid?> BarracaDoPrecoAsync(Guid precoId) =>
        db.BarracaPrecos.AsNoTracking().Where(p => p.Id == precoId)
            .Select(p => (Guid?)p.BarracaItem!.BarracaId).FirstOrDefaultAsync();

    public Task<Guid?> BarracaDoAluguelAsync(Guid aluguelId) =>
        db.Alugueis.AsNoTracking().Where(a => a.Id == aluguelId)
            .Select(a => (Guid?)a.BarracaId).FirstOrDefaultAsync();

    public async Task<PapelNaBarraca?> PapelAsync(Guid usuarioId, Guid barracaId)
    {
        if (await db.Barracas.AnyAsync(b => b.Id == barracaId && b.DonoId == usuarioId))
            return PapelNaBarraca.Dono;
        if (await db.BarracaAjudantes.AnyAsync(a => a.BarracaId == barracaId && a.UsuarioId == usuarioId))
            return PapelNaBarraca.Ajudante;
        return null;
    }
}
