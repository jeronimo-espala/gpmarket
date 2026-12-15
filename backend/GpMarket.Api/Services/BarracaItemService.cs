using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

/// <summary>Cadastro dos itens que a barraca aluga (guarda-sol, cadeira...) e dos preços de cada um.</summary>
public class BarracaItemService(IBarracaItemRepository repository, TimeProvider relogio) : IBarracaItemService
{
    // ---------- Itens ----------

    public async Task<Resultado<List<BarracaItemResponse>>> ListarAsync(Guid barracaId, bool apenasAtivos)
    {
        if (!await repository.BarracaExisteAsync(barracaId))
            return Resultado<List<BarracaItemResponse>>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var itens = await repository.ListarAsync(barracaId, apenasAtivos);
        var reposicoes = await ReposicoesDeHojeAsync(barracaId);
        return Resultado<List<BarracaItemResponse>>.Ok(
            itens.Select(i => ToResponse(i, reposicoes.GetValueOrDefault(i.Id))).ToList());
    }

    public async Task<BarracaItemResponse?> ObterAsync(Guid id)
    {
        var item = await repository.ObterPorIdAsync(id);
        return item is null ? null : ToResponse(item, await ReposicaoDeHojeAsync(item));
    }

    public async Task<Resultado<BarracaItemResponse>> CriarAsync(Guid barracaId, BarracaItemRequest request)
    {
        if (!await repository.BarracaExisteAsync(barracaId))
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var nome = request.Nome.Trim();
        if (await repository.NomeEmUsoAsync(barracaId, nome, null))
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.Conflito, $"A barraca já tem um item chamado '{nome}'.");

        var agora = DateTime.UtcNow;
        var item = new BarracaItem { Id = Guid.NewGuid(), BarracaId = barracaId, CriadoEm = agora };
        Aplicar(item, request, nome, agora);

        await repository.AdicionarItemAsync(item);
        return Resultado<BarracaItemResponse>.Ok(ToResponse(item, 0));
    }

    public async Task<Resultado<BarracaItemResponse>> AtualizarAsync(Guid id, BarracaItemRequest request)
    {
        var item = await repository.ObterPorIdAsync(id);
        if (item is null)
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.NaoEncontrado, "Item não encontrado.");

        var nome = request.Nome.Trim();
        if (await repository.NomeEmUsoAsync(item.BarracaId, nome, item.Id))
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.Conflito, $"A barraca já tem um item chamado '{nome}'.");

        Aplicar(item, request, nome, DateTime.UtcNow);
        await repository.SalvarAsync();
        return Resultado<BarracaItemResponse>.Ok(ToResponse(item, await ReposicaoDeHojeAsync(item)));
    }

    public async Task<Resultado<bool>> ExcluirAsync(Guid id)
    {
        var item = await repository.ObterPorIdAsync(id);
        if (item is null)
            return Resultado<bool>.Erro(TipoFalha.NaoEncontrado, "Item não encontrado.");

        if (await repository.TemAlugueisAsync(id))
            return Resultado<bool>.Erro(TipoFalha.Conflito,
                "Este item já foi alugado e o histórico depende dele: desative o item em vez de excluir.");

        await repository.RemoverItemAsync(item);
        return Resultado<bool>.Ok(true);
    }

    // ---------- Reposição do dia ----------

    public async Task<Resultado<BarracaItemResponse>> RegistrarReposicaoAsync(Guid itemId, Guid usuarioId, ReposicaoRequest request)
    {
        var item = await repository.ObterPorIdAsync(itemId);
        if (item is null)
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.NaoEncontrado, "Item não encontrado.");

        var quantidade = request.Quantidade ?? 0;
        if (quantidade == 0)
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.Invalido,
                "Informe quantas unidades chegaram (ou use um número negativo para retirar).");

        var reposicaoHoje = await ReposicaoDeHojeAsync(item);
        var estoque = item.QuantidadeTotal + reposicaoHoje;
        if (estoque + quantidade < 0)
            return Resultado<BarracaItemResponse>.Erro(TipoFalha.Conflito,
                $"Não dá para retirar {-quantidade}: o estoque de hoje de {item.Nome} é {estoque}.");

        await repository.AdicionarReposicaoAsync(new BarracaItemReposicao
        {
            Id = Guid.NewGuid(), BarracaItemId = item.Id, Quantidade = quantidade,
            CriadoPorId = usuarioId, CriadoEm = relogio.GetUtcNow().UtcDateTime,
        });
        return Resultado<BarracaItemResponse>.Ok(ToResponse(item, reposicaoHoje + quantidade));
    }

    private Task<Dictionary<Guid, int>> ReposicoesDeHojeAsync(Guid barracaId) =>
        repository.ReposicoesDesdeAsync(barracaId, EstoqueDoDia.InicioDeHojeUtc(relogio.GetUtcNow().UtcDateTime));

    private async Task<int> ReposicaoDeHojeAsync(BarracaItem item) =>
        (await ReposicoesDeHojeAsync(item.BarracaId)).GetValueOrDefault(item.Id);

    // ---------- Preços ----------

    public async Task<Resultado<BarracaPrecoResponse>> CriarPrecoAsync(Guid itemId, BarracaPrecoRequest request)
    {
        var item = await repository.ObterPorIdAsync(itemId);
        if (item is null)
            return Resultado<BarracaPrecoResponse>.Erro(TipoFalha.NaoEncontrado, "Item não encontrado.");

        var opcao = ValidarOpcao(request);
        if (!opcao.Sucesso)
            return Resultado<BarracaPrecoResponse>.Erro(opcao.Falha!.Value, opcao.Mensagem!);
        var (modalidade, duracao) = opcao.Valor;

        if (await repository.OpcaoPrecoEmUsoAsync(itemId, modalidade, duracao, null))
            return Resultado<BarracaPrecoResponse>.Erro(TipoFalha.Conflito, OpcaoRepetida(item.Nome, modalidade, duracao));

        var agora = DateTime.UtcNow;
        var preco = new BarracaPreco { Id = Guid.NewGuid(), BarracaItemId = itemId, CriadoEm = agora };
        Aplicar(preco, request, modalidade, duracao, agora);

        await repository.AdicionarPrecoAsync(preco);
        return Resultado<BarracaPrecoResponse>.Ok(ToResponse(preco));
    }

    public async Task<Resultado<BarracaPrecoResponse>> AtualizarPrecoAsync(Guid id, BarracaPrecoRequest request)
    {
        var preco = await repository.ObterPrecoPorIdAsync(id);
        if (preco is null)
            return Resultado<BarracaPrecoResponse>.Erro(TipoFalha.NaoEncontrado, "Preço não encontrado.");

        var opcao = ValidarOpcao(request);
        if (!opcao.Sucesso)
            return Resultado<BarracaPrecoResponse>.Erro(opcao.Falha!.Value, opcao.Mensagem!);
        var (modalidade, duracao) = opcao.Valor;

        if (await repository.OpcaoPrecoEmUsoAsync(preco.BarracaItemId, modalidade, duracao, preco.Id))
            return Resultado<BarracaPrecoResponse>.Erro(TipoFalha.Conflito, OpcaoRepetida("O item", modalidade, duracao));

        Aplicar(preco, request, modalidade, duracao, DateTime.UtcNow);
        await repository.SalvarAsync();
        return Resultado<BarracaPrecoResponse>.Ok(ToResponse(preco));
    }

    public async Task<Resultado<bool>> ExcluirPrecoAsync(Guid id)
    {
        // Sempre permitido: o aluguel guarda uma cópia do valor, não aponta para o preço.
        var preco = await repository.ObterPrecoPorIdAsync(id);
        if (preco is null)
            return Resultado<bool>.Erro(TipoFalha.NaoEncontrado, "Preço não encontrado.");

        await repository.RemoverPrecoAsync(preco);
        return Resultado<bool>.Ok(true);
    }

    // ---------- Regras / mapeamento ----------

    /// <summary>Modalidade válida e duração só (e obrigatoriamente) no período.</summary>
    private static Resultado<(ModalidadeCobranca, int?)> ValidarOpcao(BarracaPrecoRequest r)
    {
        var texto = r.Modalidade.Trim().ToLowerInvariant();
        var encontrada = EnumTextos.Modalidade.FirstOrDefault(p => p.Value == texto);
        if (encontrada.Value is null)
            return Resultado<(ModalidadeCobranca, int?)>.Erro(TipoFalha.Invalido,
                "Modalidade inválida. Use: " + string.Join(", ", EnumTextos.Modalidade.Values) + ".");

        var modalidade = encontrada.Key;
        if (modalidade == ModalidadeCobranca.Periodo && r.DuracaoHoras is null)
            return Resultado<(ModalidadeCobranca, int?)>.Erro(TipoFalha.Invalido,
                "Informe duracaoHoras para a modalidade 'periodo'.");
        if (modalidade != ModalidadeCobranca.Periodo && r.DuracaoHoras is not null)
            return Resultado<(ModalidadeCobranca, int?)>.Erro(TipoFalha.Invalido,
                $"duracaoHoras só vale para a modalidade 'periodo', não para '{texto}'.");

        return Resultado<(ModalidadeCobranca, int?)>.Ok((modalidade, r.DuracaoHoras));
    }

    private static string OpcaoRepetida(string nomeItem, ModalidadeCobranca m, int? duracao) =>
        $"{nomeItem} já tem a opção " +
        (m == ModalidadeCobranca.Periodo ? $"'período de {duracao}h'." : $"'{EnumTextos.Modalidade[m]}'.");

    private static void Aplicar(BarracaItem i, BarracaItemRequest r, string nome, DateTime agora)
    {
        i.Nome = nome;
        i.QuantidadeTotal = r.QuantidadeTotal!.Value;
        i.Ativo = r.Ativo;
        i.AtualizadoEm = agora;
    }

    private static void Aplicar(BarracaPreco p, BarracaPrecoRequest r, ModalidadeCobranca modalidade, int? duracao, DateTime agora)
    {
        p.Modalidade = modalidade;
        p.DuracaoHoras = duracao;
        p.Valor = r.Valor!.Value;
        p.Ativo = r.Ativo;
        p.AtualizadoEm = agora;
    }

    private static BarracaItemResponse ToResponse(BarracaItem i, int reposicaoHoje) => new(
        i.Id, i.BarracaId, i.Nome, i.QuantidadeTotal, reposicaoHoje, i.Ativo, i.CriadoEm, i.AtualizadoEm,
        i.Precos
            .OrderBy(p => p.Modalidade).ThenBy(p => p.DuracaoHoras)
            .Select(ToResponse).ToList());

    private static BarracaPrecoResponse ToResponse(BarracaPreco p) => new(
        p.Id, p.BarracaItemId, EnumTextos.Modalidade[p.Modalidade], p.DuracaoHoras, p.Valor,
        p.Ativo, p.CriadoEm, p.AtualizadoEm);
}
