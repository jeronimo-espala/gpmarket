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

    public Task<Usuario?> ObterPorCpfAsync(string cpf) =>
        db.Usuarios.FirstOrDefaultAsync(u => u.Cpf == cpf);

    public async Task<List<Usuario>> ListarAsync(PapelUsuario? papel, string? busca)
    {
        var query = db.Usuarios.AsNoTracking();
        if (papel is { } p) query = query.Where(u => u.Papel == p);
        if (!string.IsNullOrWhiteSpace(busca))
        {
            var termo = $"%{busca.Trim()}%";
            query = query.Where(u => EF.Functions.ILike(u.Nome, termo) || EF.Functions.ILike(u.Login, termo));
        }
        return await query.OrderBy(u => u.Nome).ToListAsync();
    }

    public async Task AdicionarAsync(Usuario usuario)
    {
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
    }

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
