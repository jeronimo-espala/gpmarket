using GpMarket.Api.Data;
using GpMarket.Api.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace GpMarket.Api.Repositories;

public class AluguelRepository(AppDbContext db) : IAluguelRepository
{
    public Task<bool> BarracaExisteAsync(Guid barracaId) =>
        db.Barracas.AnyAsync(b => b.Id == barracaId);

    public async Task<ModoPraia?> ObterModoDaBarracaAsync(Guid barracaId) =>
        await db.Barracas.AsNoTracking()
            .Where(b => b.Id == barracaId)
            .Select(b => (ModoPraia?)b.Modo)
            .FirstOrDefaultAsync();

    public Task<List<BarracaItem>> ListarItensAtivosComPrecosAsync(Guid barracaId) =>
        db.BarracaItens.AsNoTracking()
            .Where(i => i.BarracaId == barracaId && i.Ativo)
            .Include(i => i.Precos.Where(p => p.Ativo))
            .OrderBy(i => i.Nome)
            .ToListAsync();

    public Task<Dictionary<Guid, int>> QuantidadesAlugadasAsync(Guid barracaId) =>
        db.AluguelItens.AsNoTracking()
            .Where(i => i.Aluguel!.BarracaId == barracaId && i.Aluguel.Status == StatusAluguel.Ativo)
            .GroupBy(i => i.BarracaItemId)
            .Select(g => new { ItemId = g.Key, Quantidade = g.Sum(i => i.Quantidade) })
            .ToDictionaryAsync(x => x.ItemId, x => x.Quantidade);

    public Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc) =>
        db.ReposicoesDesdeAsync(barracaId, desdeUtc);

    public Task<List<BarracaPreco>> ObterPrecosAsync(IEnumerable<Guid> ids)
    {
        var lista = ids.Distinct().ToList();
        return db.BarracaPrecos.AsNoTracking()
            .Include(p => p.BarracaItem)
            .Where(p => lista.Contains(p.Id))
            .ToListAsync();
    }

    public Task<bool> CodigoAcessoExisteAsync(string codigoAcesso) =>
        db.Alugueis.AnyAsync(a => a.CodigoAcesso == codigoAcesso);

    public Task<List<Aluguel>> ListarAsync(Guid barracaId, StatusAluguel? status)
    {
        var query = db.Alugueis.AsNoTracking()
            .Include(a => a.Itens).ThenInclude(i => i.BarracaItem)
            .Where(a => a.BarracaId == barracaId);

        if (status is not null)
            query = query.Where(a => a.Status == status);

        return query.OrderByDescending(a => a.IniciadoEm).ToListAsync();
    }

    public Task<List<Aluguel>> ListarEncerradosAReceberAsync(Guid barracaId, DateTime desde) =>
        db.Alugueis.AsNoTracking()
            .Include(a => a.Itens).ThenInclude(i => i.BarracaItem)
            .Where(a => a.BarracaId == barracaId && a.Status == StatusAluguel.Finalizado
                && a.PagoEm == null && a.FinalizadoEm >= desde)
            .OrderByDescending(a => a.FinalizadoEm)
            .ToListAsync();

    public Task<Aluguel?> ObterPorIdAsync(Guid id) =>
        db.Alugueis
            .Include(a => a.Itens).ThenInclude(i => i.BarracaItem)
            .FirstOrDefaultAsync(a => a.Id == id);

    public Task<Aluguel?> ObterPorCodigoAcessoAsync(string codigoAcesso) =>
        db.Alugueis
            .Include(a => a.Barraca)
            .Include(a => a.Itens).ThenInclude(i => i.BarracaItem)
            .FirstOrDefaultAsync(a => a.CodigoAcesso == codigoAcesso);

    public async Task AdicionarAsync(Aluguel aluguel)
    {
        db.Alugueis.Add(aluguel);
        await db.SaveChangesAsync();
    }

    public async Task AdicionarNumeradoAsync(Aluguel aluguel, DateTime inicioDoDiaUtc)
    {
        db.Alugueis.Add(aluguel);
        for (var tentativa = 1; ; tentativa++)
        {
            var maior = await db.Alugueis
                .Where(a => a.BarracaId == aluguel.BarracaId && a.IniciadoEm >= inicioDoDiaUtc && a.NumeroDoDia != null)
                .MaxAsync(a => (int?)a.NumeroDoDia) ?? 0;
            aluguel.NumeroDoDia = (short)(maior + 1);
            try
            {
                await db.SaveChangesAsync();
                return;
            }
            catch (DbUpdateException e) when (tentativa < 5 && e.InnerException is PostgresException
                { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ux_alugueis_numero_do_dia" })
            {
                // Outro aparelho pegou o mesmo número: o aluguel continua pendente; recalcula e tenta de novo.
            }
        }
    }

    public async Task AtualizarAsync(Aluguel aluguel)
    {
        // O aluguel vem rastreado de ObterPorId/ObterPorCodigoAcesso: basta salvar.
        // (Update() marcaria também o item e a barraca carregados junto como alterados.)
        await db.SaveChangesAsync();
    }
}
