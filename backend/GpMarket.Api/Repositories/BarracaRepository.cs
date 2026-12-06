using GpMarket.Api.Data;
using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

public class BarracaRepository(AppDbContext db) : IBarracaRepository
{
    public async Task<List<Barraca>> ListarAsync(Guid usuarioId, string? busca, bool apenasAtivas)
    {
        var query = db.Barracas.AsNoTracking()
            .Where(b => b.DonoId == usuarioId || b.Ajudantes.Any(a => a.UsuarioId == usuarioId));

        if (apenasAtivas)
            query = query.Where(b => b.Ativa);

        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = $"%{busca.Trim()}%";
            query = query.Where(b =>
                EF.Functions.ILike(b.Nome, termo) ||
                EF.Functions.ILike(b.Praia, termo) ||
                EF.Functions.ILike(b.Cidade, termo));
        }

        return await query.OrderBy(b => b.Nome).ToListAsync();
    }

    public Task<Barraca?> ObterPorIdAsync(Guid id) =>
        db.Barracas.FirstOrDefaultAsync(b => b.Id == id);

    public async Task AtualizarAsync(Barraca barraca)
    {
        db.Barracas.Update(barraca);
        await db.SaveChangesAsync();
    }
}
