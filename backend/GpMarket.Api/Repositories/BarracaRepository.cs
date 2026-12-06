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
        // A entidade já vem rastreada (ObterPorIdAsync); Update marcaria todas as colunas como alteradas.
        await db.SaveChangesAsync();
    }

    public async Task<List<Barraca>> ListarTodasAsync(string? busca)
    {
        var query = db.Barracas.AsNoTracking()
            .Include(b => b.Dono)
            .Include(b => b.Ajudantes).ThenInclude(a => a.Usuario)
            .AsQueryable();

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

    public Task<Barraca?> ObterCompletaAsync(Guid id) =>
        db.Barracas
            .Include(b => b.Dono)
            .Include(b => b.Ajudantes).ThenInclude(a => a.Usuario)
            .FirstOrDefaultAsync(b => b.Id == id);

    public async Task AdicionarAsync(Barraca barraca)
    {
        db.Barracas.Add(barraca);
        await db.SaveChangesAsync();
    }

    public async Task RemoverAsync(Barraca barraca)
    {
        db.Barracas.Remove(barraca);
        await db.SaveChangesAsync();
    }

    public async Task SalvarAsync() => await db.SaveChangesAsync();

    public Task<bool> TemComoDonoAsync(Guid usuarioId) =>
        db.Barracas.AnyAsync(b => b.DonoId == usuarioId);

    public Task<bool> EstaVinculadoAsync(Guid usuarioId) =>
        db.Barracas.AnyAsync(b => b.DonoId == usuarioId || b.Ajudantes.Any(a => a.UsuarioId == usuarioId));
}
