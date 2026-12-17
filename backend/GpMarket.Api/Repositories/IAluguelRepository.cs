using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IAluguelRepository
{
    Task<bool> BarracaExisteAsync(Guid barracaId);

    /// <returns>O modo atual da barraca, ou null quando ela não existe.</returns>
    Task<ModoPraia?> ObterModoDaBarracaAsync(Guid barracaId);

    /// <summary>Itens ativos da barraca com as opções de preço ativas.</summary>
    Task<List<BarracaItem>> ListarItensAtivosComPrecosAsync(Guid barracaId);

    /// <summary>Unidades em aluguéis ativos, por barraca_item_id.</summary>
    Task<Dictionary<Guid, int>> QuantidadesAlugadasAsync(Guid barracaId);

    /// <summary>Soma das reposições de cada item da barraca lançadas a partir de <paramref name="desdeUtc"/>.</summary>
    Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc);

    /// <summary>Preços pelos ids, com o item carregado.</summary>
    Task<List<BarracaPreco>> ObterPrecosAsync(IEnumerable<Guid> ids);

    Task<bool> CodigoAcessoExisteAsync(string codigoAcesso);
    Task<List<Aluguel>> ListarAsync(Guid barracaId, StatusAluguel? status);

    /// <summary>Finalizados desde a data e ainda sem recebimento confirmado, mais recente primeiro.</summary>
    Task<List<Aluguel>> ListarEncerradosAReceberAsync(Guid barracaId, DateTime desde);

    /// <summary>Com os itens (e o BarracaItem de cada um) carregados.</summary>
    Task<Aluguel?> ObterPorIdAsync(Guid id);

    /// <summary>Com a barraca e os itens carregados.</summary>
    Task<Aluguel?> ObterPorCodigoAcessoAsync(string codigoAcesso);

    Task AdicionarAsync(Aluguel aluguel);

    /// <summary>
    /// Grava o aluguel com o próximo número do dia da barraca (maior desde inicioDoDiaUtc + 1,
    /// cancelados inclusive). Se outro aparelho pegar o mesmo número ao mesmo tempo, tenta o seguinte.
    /// </summary>
    Task AdicionarNumeradoAsync(Aluguel aluguel, DateTime inicioDoDiaUtc);
    Task AtualizarAsync(Aluguel aluguel);
}
