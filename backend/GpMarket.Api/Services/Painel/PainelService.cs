using GpMarket.Api.Dtos;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services.Painel;

/// <summary>Painel web do dono: busca o que precisa e entrega as contas prontas de <see cref="PainelCalculos"/>.</summary>
public class PainelService(IPainelRepository repository, TimeProvider relogio) : IPainelService
{
    private const int DiasPadrao = 30;
    private const int DiasMaximo = 366;

    public async Task<List<PainelBarracaResponse>> BarracasAsync(Guid donoId) =>
        (await repository.BarracasDoDonoAsync(donoId))
            .Select(b => new PainelBarracaResponse(b.Id, b.Nome, b.Praia, b.Cidade, b.Ativa))
            .ToList();

    public async Task<HojeResponse> HojeAsync(Guid barracaId)
    {
        var agora = relogio.GetUtcNow().UtcDateTime;
        var hoje = FusoBarraca.DiaLocal(agora);
        var ativos = await repository.AtivosAsync(barracaId);
        var encerrados = await repository.EncerradosEntreAsync(barracaId,
            FusoBarraca.InicioDoDiaUtc(hoje), FusoBarraca.InicioDoDiaUtc(hoje.AddDays(1)));
        var itens = await repository.ItensAtivosAsync(barracaId);
        var reposicoes = await repository.ReposicoesDesdeAsync(barracaId, FusoBarraca.InicioDoDiaUtc(hoje));
        return PainelCalculos.Hoje(ativos, encerrados, itens, reposicoes, agora);
    }

    public async Task<Resultado<FinanceiroResponse>> FinanceiroAsync(Guid barracaId, DateOnly? de, DateOnly? ate)
    {
        var (inicio, fim, erro) = Periodo(de, ate);
        if (erro is not null)
            return Resultado<FinanceiroResponse>.Erro(TipoFalha.Invalido, erro);
        var encerrados = await EncerradosAsync(barracaId, inicio, fim);
        return Resultado<FinanceiroResponse>.Ok(PainelCalculos.Financeiro(encerrados, inicio, fim));
    }

    public async Task<Resultado<(byte[] Conteudo, string NomeArquivo)>> FinanceiroCsvAsync(Guid barracaId, DateOnly? de, DateOnly? ate)
    {
        var (inicio, fim, erro) = Periodo(de, ate);
        if (erro is not null)
            return Resultado<(byte[], string)>.Erro(TipoFalha.Invalido, erro);
        var encerrados = await EncerradosAsync(barracaId, inicio, fim);
        return Resultado<(byte[], string)>.Ok(
            (CsvFinanceiro.Gerar(encerrados), $"financeiro-{inicio:yyyy-MM-dd}-a-{fim:yyyy-MM-dd}.csv"));
    }

    private Task<List<Models.Aluguel>> EncerradosAsync(Guid barracaId, DateOnly de, DateOnly ate) =>
        repository.EncerradosEntreAsync(barracaId, FusoBarraca.InicioDoDiaUtc(de), FusoBarraca.InicioDoDiaUtc(ate.AddDays(1)));

    /// <summary>Completa a data que faltar (até hoje; 30 dias) e valida o período.</summary>
    private (DateOnly De, DateOnly Ate, string? Erro) Periodo(DateOnly? de, DateOnly? ate)
    {
        var hoje = FusoBarraca.DiaLocal(relogio.GetUtcNow().UtcDateTime);
        // Limite antes de qualquer conta com as datas: perto de DateOnly.Min/MaxValue elas estourariam.
        var minimo = new DateOnly(2000, 1, 1);
        var maximo = hoje.AddYears(1);
        if (de is { } d && (d < minimo || d > maximo) || ate is { } a && (a < minimo || a > maximo))
            return (de ?? hoje, ate ?? hoje, "Escolha datas entre 2000 e o ano que vem.");
        var fim = ate ?? hoje;
        var inicio = de ?? fim.AddDays(-(DiasPadrao - 1));
        if (inicio > fim) return (inicio, fim, "A data inicial é depois da final.");
        if (fim.DayNumber - inicio.DayNumber + 1 > DiasMaximo) return (inicio, fim, "Escolha um período de até 366 dias.");
        return (inicio, fim, null);
    }
}
