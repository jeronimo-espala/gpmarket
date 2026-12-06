using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Tests.Fakes;

/// <summary>Só o que o pedido de encerramento usa; o resto não é chamado nestes testes.</summary>
public class FakeAluguelRepository : IAluguelRepository
{
    public List<Aluguel> Alugueis { get; } = [];

    public Task<Aluguel?> ObterPorCodigoAcessoAsync(string codigoAcesso) =>
        Task.FromResult(Alugueis.FirstOrDefault(a => a.CodigoAcesso == codigoAcesso));

    public Task AtualizarAsync(Aluguel aluguel) => Task.CompletedTask;

    public Task<bool> BarracaExisteAsync(Guid barracaId) => throw new NotImplementedException();
    public Task<List<BarracaItem>> ListarItensAtivosComPrecosAsync(Guid barracaId) => throw new NotImplementedException();
    public Task<Dictionary<Guid, int>> QuantidadesAlugadasAsync(Guid barracaId) => throw new NotImplementedException();
    public Task<List<BarracaPreco>> ObterPrecosAsync(IEnumerable<Guid> ids) => throw new NotImplementedException();
    public Task<bool> CodigoAcessoExisteAsync(string codigoAcesso) => throw new NotImplementedException();
    public Task<List<Aluguel>> ListarAsync(Guid barracaId, StatusAluguel? status) => throw new NotImplementedException();
    public Task<Aluguel?> ObterPorIdAsync(Guid id) => throw new NotImplementedException();
    public Task AdicionarAsync(Aluguel aluguel) => throw new NotImplementedException();
}
