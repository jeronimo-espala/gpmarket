using GpMarket.Api.Data;
using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace GpMarket.Api.Repositories;

public class BarracaItemRepository(AppDbContext db) : IBarracaItemRepository
{
    public Task<bool> BarracaExisteAsync(Guid barracaId) =>
        db.Barracas.AnyAsync(b => b.Id == barracaId);

    public Task<List<BarracaItem>> ListarAsync(Guid barracaId, bool apenasAtivos)
    {
        var query = db.BarracaItens.AsNoTracking()
            .Include(i => i.Precos)
            .Where(i => i.BarracaId == barracaId);

        if (apenasAtivos)
            query = query.Where(i => i.Ativo);

        return query.OrderBy(i => i.Nome).ToListAsync();
    }

    public Task<BarracaItem?> ObterPorIdAsync(Guid id) =>
        db.BarracaItens.Include(i => i.Precos).FirstOrDefaultAsync(i => i.Id == id);

    public Task<bool> NomeEmUsoAsync(Guid barracaId, string nome, Guid? ignorarItemId)
    {
        var nomeMinusculo = nome.ToLower();
        return db.BarracaItens.AnyAsync(i =>
            i.BarracaId == barracaId && i.Nome.ToLower() == nomeMinusculo && i.Id != ignorarItemId);
    }

    public Task<bool> TemAlugueisAsync(Guid itemId) =>
        db.AluguelItens.AnyAsync(i => i.BarracaItemId == itemId);

    public async Task AdicionarItemAsync(BarracaItem item)
    {
        db.BarracaItens.Add(item);
        await db.SaveChangesAsync();
    }

    public async Task RemoverItemAsync(BarracaItem item)
    {
        db.BarracaItens.Remove(item); // os preços vão junto (cascata)
        await db.SaveChangesAsync();
    }

    public Task<BarracaPreco?> ObterPrecoPorIdAsync(Guid id) =>
        db.BarracaPrecos.FirstOrDefaultAsync(p => p.Id == id);

    public Task<bool> OpcaoPrecoEmUsoAsync(Guid itemId, ModalidadeCobranca modalidade, int? duracaoHoras, Guid? ignorarPrecoId) =>
        db.BarracaPrecos.AnyAsync(p =>
            p.BarracaItemId == itemId && p.Modalidade == modalidade &&
            p.DuracaoHoras == duracaoHoras && p.Id != ignorarPrecoId);

    public async Task AdicionarPrecoAsync(BarracaPreco preco)
    {
        db.BarracaPrecos.Add(preco);
        await db.SaveChangesAsync();
    }

    public async Task RemoverPrecoAsync(BarracaPreco preco)
    {
        db.BarracaPrecos.Remove(preco);
        await db.SaveChangesAsync();
    }

    public Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) =>
        db.ReposicoesDesdeAsync(barracaId, desdeUtc);

    public async Task AdicionarReposicaoAsync(BarracaItemReposicao reposicao)
    {
        db.BarracaItemReposicoes.Add(reposicao);
        await db.SaveChangesAsync();
    }

    public Task SalvarAsync() => db.SaveChangesAsync();
}
