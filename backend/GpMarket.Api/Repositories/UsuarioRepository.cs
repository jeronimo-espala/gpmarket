using GpMarket.Api.Data;
using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

public class UsuarioRepository(AppDbContext db) : IUsuarioRepository
{
    public Task<Usuario?> ObterPorLoginAsync(string login)
    {
        var minusculo = login.ToLowerInvariant();
        return db.Usuarios.FirstOrDefaultAsync(u => u.Login.ToLower() == minusculo);
    }

    public Task<Usuario?> ObterPorIdAsync(Guid id) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);

    public Task<Sessao?> ObterSessaoPorHashAsync(string tokenHash) =>
        db.Sessoes.Include(s => s.Usuario).FirstOrDefaultAsync(s => s.TokenHash == tokenHash);

    public async Task AdicionarSessaoAsync(Sessao s)
    {
        db.Sessoes.Add(s);
        await db.SaveChangesAsync();
    }

    public async Task RemoverSessaoAsync(string tokenHash) =>
        await db.Sessoes.Where(s => s.TokenHash == tokenHash).ExecuteDeleteAsync();

    public async Task RemoverSessoesAsync(Guid usuarioId, string? excetoTokenHash = null) =>
        await db.Sessoes
            .Where(s => s.UsuarioId == usuarioId && s.TokenHash != excetoTokenHash)
            .ExecuteDeleteAsync();

    public async Task SalvarAsync() => await db.SaveChangesAsync();
}
