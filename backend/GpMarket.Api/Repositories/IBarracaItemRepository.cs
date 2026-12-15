using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

public interface IBarracaItemRepository
{
    Task<bool> BarracaExisteAsync(Guid barracaId);

    /// <summary>Itens da barraca com os preços carregados.</summary>
    Task<List<BarracaItem>> ListarAsync(Guid barracaId, bool apenasAtivos);

    /// <summary>Com os preços carregados.</summary>
    Task<BarracaItem?> ObterPorIdAsync(Guid id);

    /// <summary>Já existe item com esse nome na barraca (sem diferenciar maiúsculas)?</summary>
    Task<bool> NomeEmUsoAsync(Guid barracaId, string nome, Guid? ignorarItemId);

    /// <summary>O item aparece em algum aluguel (de qualquer status)?</summary>
    Task<bool> TemAlugueisAsync(Guid itemId);

    Task AdicionarItemAsync(BarracaItem item);
    Task RemoverItemAsync(BarracaItem item);

    Task<BarracaPreco?> ObterPrecoPorIdAsync(Guid id);

    /// <summary>Já existe essa opção (modalidade + duração) no item?</summary>
    Task<bool> OpcaoPrecoEmUsoAsync(Guid itemId, ModalidadeCobranca modalidade, int? duracaoHoras, Guid? ignorarPrecoId);

    Task AdicionarPrecoAsync(BarracaPreco preco);
    Task RemoverPrecoAsync(BarracaPreco preco);

    /// <summary>Soma das reposições de cada item da barraca lançadas a partir de <paramref name="desdeUtc"/>.</summary>
    Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc);

    Task AdicionarReposicaoAsync(BarracaItemReposicao reposicao);

    /// <summary>Salva alterações em entidades já rastreadas (vindas dos Obter...).</summary>
    Task SalvarAsync();
}
