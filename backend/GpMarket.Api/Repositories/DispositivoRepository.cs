using GpMarket.Api.Data;
using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

public class DispositivoRepository(AppDbContext db) : IDispositivoRepository
{
    public Task<bool> BarracaExisteAsync(Guid barracaId) =>
        db.Barracas.AnyAsync(b => b.Id == barracaId);

    public Task<BarracaDispositivo?> ObterAsync(string token, Guid barracaId) =>
        db.BarracaDispositivos.FirstOrDefaultAsync(d => d.TokenPush == token && d.BarracaId == barracaId);

    public Task<List<string>> ListarTokensAsync(Guid barracaId) =>
        db.BarracaDispositivos.AsNoTracking()
            .Where(d => d.BarracaId == barracaId)
            .Select(d => d.TokenPush)
            .ToListAsync();

    public async Task AdicionarAsync(BarracaDispositivo dispositivo)
    {
        db.BarracaDispositivos.Add(dispositivo);
        await db.SaveChangesAsync();
    }

    // Vem rastreado de ObterAsync: basta salvar.
    public async Task AtualizarAsync(BarracaDispositivo dispositivo) => await db.SaveChangesAsync();

    public async Task RemoverPorTokensAsync(IEnumerable<string> tokens)
    {
        var lista = tokens.ToList();
        if (lista.Count == 0) return;
        await db.BarracaDispositivos.Where(d => lista.Contains(d.TokenPush)).ExecuteDeleteAsync();
    }

    public async Task RemoverDoUsuarioAsync(Guid usuarioId, Guid? barracaId = null) =>
        await db.BarracaDispositivos
            .Where(d => d.UsuarioId == usuarioId && (barracaId == null || d.BarracaId == barracaId))
            .ExecuteDeleteAsync();
}
