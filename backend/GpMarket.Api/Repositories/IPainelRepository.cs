using GpMarket.Api.Models;

namespace GpMarket.Api.Repositories;

/// <summary>
/// Consultas do painel do dono (só leitura). Os aluguéis vêm sem rastreamento, com os itens
/// (e o BarracaItem de cada um), quem criou e quem encerrou.
/// </summary>
public interface IPainelRepository
{
    /// <summary>Barracas de que o usuário é dono, por nome.</summary>
    Task<List<Barraca>> BarracasDoDonoAsync(Guid donoId);

    Task<List<Aluguel>> AtivosAsync(Guid barracaId);

    /// <summary>Finalizados e cancelados com deUtc &lt;= finalizado_em &lt; ateUtcExclusivo.</summary>
    Task<List<Aluguel>> EncerradosEntreAsync(Guid barracaId, DateTime deUtc, DateTime ateUtcExclusivo);

    Task<List<BarracaItem>> ItensAtivosAsync(Guid barracaId);

    /// <summary>Soma das reposições de cada item da barraca lançadas a partir de <paramref name="desdeUtc"/>.</summary>
    Task<Dictionary<Guid, int>> ReposicoesDesdeAsync(Guid barracaId, DateTime desdeUtc);
}
