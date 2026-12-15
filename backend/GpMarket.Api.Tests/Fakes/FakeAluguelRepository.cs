using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Em memória: o que o pedido de encerramento e o ciclo criar/finalizar/cancelar usam.</summary>
public class FakeAluguelRepository : IAluguelRepository
{
    public List<Aluguel> Alugueis { get; } = [];
    public List<BarracaPreco> Precos { get; } = [];

    public Task<bool> BarracaExisteAsync(Guid barracaId) => Task.FromResult(true);

    public Task<List<BarracaPreco>> ObterPrecosAsync(IEnumerable<Guid> ids) =>
        Task.FromResult(Precos.Where(p => ids.Contains(p.Id)).ToList());

    public Task<Dictionary<Guid, int>> QuantidadesAlugadasAsync(Guid barracaId) =>
        Task.FromResult(new Dictionary<Guid, int>());

    public Task<bool> CodigoAcessoExisteAsync(string codigoAcesso) => Task.FromResult(false);

    public Task AdicionarAsync(Aluguel aluguel)
    {
        Alugueis.Add(aluguel);
        return Task.CompletedTask;
    }

    public Task<Aluguel?> ObterPorIdAsync(Guid id) =>
        Task.FromResult(Alugueis.FirstOrDefault(a => a.Id == id));

    public Task<Aluguel?> ObterPorCodigoAcessoAsync(string codigoAcesso) =>
        Task.FromResult(Alugueis.FirstOrDefault(a => a.CodigoAcesso == codigoAcesso));

    public Task AtualizarAsync(Aluguel aluguel) => Task.CompletedTask;

    public Task<List<Aluguel>> ListarEncerradosAReceberAsync(Guid barracaId, DateTime desde) =>
        Task.FromResult(Alugueis
            .Where(a => a.BarracaId == barracaId && a.Status == StatusAluguel.Finalizado
                && a.PagoEm == null && a.FinalizadoEm >= desde)
            .OrderByDescending(a => a.FinalizadoEm).ToList());

    public Task<List<BarracaItem>> ListarItensAtivosComPrecosAsync(Guid barracaId) => throw new NotImplementedException();
    public Task<List<Aluguel>> ListarAsync(Guid barracaId, StatusAluguel? status) => throw new NotImplementedException();
}
