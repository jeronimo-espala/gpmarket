using System.Security.Cryptography;
using GpMarket.Api.Data;
using GpMarket.Api.Dtos;
using GpMarket.Api.Models;
using GpMarket.Api.Notificacoes;
using GpMarket.Api.Repositories;

namespace GpMarket.Api.Services;

public class AluguelService(IAluguelRepository repository, IConfiguration config, IFilaNotificacoes notificacoes)
    : IAluguelService
{
    private const string CaracteresCodigo = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz23456789";
    private const int TamanhoCodigo = 10;

    public async Task<Resultado<List<DisponibilidadeItemResponse>>> DisponibilidadeAsync(Guid barracaId)
    {
        if (!await repository.BarracaExisteAsync(barracaId))
            return Resultado<List<DisponibilidadeItemResponse>>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var itens = await repository.ListarItensAtivosComPrecosAsync(barracaId);
        var alugadas = await repository.QuantidadesAlugadasAsync(barracaId);
        var reposicoes = await ReposicoesDeHojeAsync(barracaId);

        var resposta = itens.Select(i =>
        {
            var alugada = alugadas.GetValueOrDefault(i.Id);
            var reposicao = reposicoes.GetValueOrDefault(i.Id);
            var precos = i.Precos
                .OrderBy(p => p.Modalidade).ThenBy(p => p.DuracaoHoras)
                .Select(p => new PrecoResponse(p.Id, EnumTextos.Modalidade[p.Modalidade], p.DuracaoHoras, p.Valor))
                .ToList();
            return new DisponibilidadeItemResponse(
                i.Id, i.Nome, i.QuantidadeTotal, reposicao, alugada,
                EstoqueDoDia.Disponivel(i.QuantidadeTotal, reposicao, alugada), precos);
        }).ToList();

        return Resultado<List<DisponibilidadeItemResponse>>.Ok(resposta);
    }

    private Task<Dictionary<Guid, int>> ReposicoesDeHojeAsync(Guid barracaId) =>
        repository.ReposicoesDesdeAsync(barracaId, EstoqueDoDia.InicioDeHojeUtc(DateTime.UtcNow));

    public async Task<Resultado<AluguelResponse>> CriarAsync(Guid barracaId, Guid usuarioId, CriarAluguelRequest request)
    {
        if (await repository.ObterModoDaBarracaAsync(barracaId) is not { } modo)
            return Resultado<AluguelResponse>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var precos = (await repository.ObterPrecosAsync(request.Itens.Select(i => i.PrecoId)))
            .ToDictionary(p => p.Id);

        // Consistência dos dados: o preço precisa existir e ser desta barraca.
        foreach (var linha in request.Itens)
        {
            if (!precos.TryGetValue(linha.PrecoId, out var preco))
                return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, $"Preço {linha.PrecoId} não encontrado.");
            if (preco.BarracaItem!.BarracaId != barracaId)
                return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, $"Preço {linha.PrecoId} é de outra barraca.");
        }

        // Regras de negócio que não bloqueiam: viram avisos para o app mostrar.
        var avisos = new List<string>();
        var alugadas = await repository.QuantidadesAlugadasAsync(barracaId);
        var reposicoes = await ReposicoesDeHojeAsync(barracaId);
        var pedidasPorItem = request.Itens
            .GroupBy(l => precos[l.PrecoId].BarracaItemId)
            .Select(g => (Item: precos[g.First().PrecoId].BarracaItem!, Quantidade: g.Sum(l => l.Quantidade)));
        foreach (var (item, quantidade) in pedidasPorItem)
        {
            var disponivel = EstoqueDoDia.Disponivel(
                item.QuantidadeTotal, reposicoes.GetValueOrDefault(item.Id), alugadas.GetValueOrDefault(item.Id));
            if (quantidade > disponivel)
                avisos.Add($"{item.Nome}: pediu {quantidade}, disponíveis {disponivel}.");
            if (!item.Ativo)
                avisos.Add($"{item.Nome}: item está inativo.");
        }
        foreach (var preco in request.Itens.Select(l => precos[l.PrecoId]).DistinctBy(p => p.Id).Where(p => !p.Ativo))
            avisos.Add($"{preco.BarracaItem!.Nome}: a opção de preço '{Descrever(preco)}' está inativa.");

        var pagarNoFim = request.PagarNoFim ?? true;
        FormaPagamento? forma = null;
        if (Limpar(request.FormaPagamento) is not null)
        {
            if (!TryForma(request.FormaPagamento, out var f))
                return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, MensagemFormaInvalida);
            forma = f;
        }
        else if (!pagarNoFim)
            return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, "Escolha a forma de pagamento.");

        var agora = DateTime.UtcNow;
        var aluguel = new Aluguel
        {
            Id = Guid.NewGuid(),
            BarracaId = barracaId,
            CodigoAcesso = await GerarCodigoAcessoAsync(),
            ClienteNome = Limpar(request.ClienteNome),
            ClienteTelefone = Limpar(request.ClienteTelefone),
            Modo = modo,
            Status = StatusAluguel.Ativo,
            IniciadoEm = agora,
            FormaPagamento = forma,
            PagarNoFim = pagarNoFim,
            CriadoPorId = usuarioId,
            CriadoEm = agora,
            AtualizadoEm = agora,
            Itens = request.Itens.Select(l =>
            {
                var preco = precos[l.PrecoId];
                return new AluguelItem
                {
                    Id = Guid.NewGuid(),
                    BarracaItemId = preco.BarracaItemId,
                    Quantidade = l.Quantidade,
                    Modalidade = preco.Modalidade,
                    DuracaoHoras = preco.DuracaoHoras,
                    ValorTabela = preco.Valor,
                    ValorUnitario = l.ValorUnitario ?? preco.Valor,
                };
            }).ToList()
        };

        if (!pagarNoFim)
        {
            aluguel.ValorTotal = request.ValorPago ?? CalculoAluguel.ValorPrimeiroBloco(aluguel.Itens);
            aluguel.PagoEm = request.Recebido ? agora : null;
        }

        await repository.AdicionarNumeradoAsync(aluguel, EstoqueDoDia.InicioDeHojeUtc(agora));

        // Os itens recém-criados não têm o BarracaItem carregado: preenche para a resposta.
        foreach (var item in aluguel.Itens)
            item.BarracaItem = precos.Values.First(p => p.BarracaItemId == item.BarracaItemId).BarracaItem;

        return Resultado<AluguelResponse>.Ok(ToResponse(aluguel, avisos));
    }

    public async Task<Resultado<List<AluguelResponse>>> ListarAsync(Guid barracaId, string? status)
    {
        StatusAluguel? filtro = null;
        if (!string.IsNullOrWhiteSpace(status))
        {
            var encontrado = EnumTextos.StatusAluguel.FirstOrDefault(p => p.Value == status.Trim().ToLowerInvariant());
            if (encontrado.Value is null)
                return Resultado<List<AluguelResponse>>.Erro(TipoFalha.Invalido,
                    "Status inválido. Use: " + string.Join(", ", EnumTextos.StatusAluguel.Values) + ".");
            filtro = encontrado.Key;
        }

        if (!await repository.BarracaExisteAsync(barracaId))
            return Resultado<List<AluguelResponse>>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var alugueis = await repository.ListarAsync(barracaId, filtro);
        return Resultado<List<AluguelResponse>>.Ok(alugueis.Select(a => ToResponse(a)).ToList());
    }

    /// <summary>Encerrados nos últimos 7 dias sem o "Recebi" do dono.</summary>
    public async Task<Resultado<List<AluguelResponse>>> ListarEncerradosAReceberAsync(Guid barracaId)
    {
        if (!await repository.BarracaExisteAsync(barracaId))
            return Resultado<List<AluguelResponse>>.Erro(TipoFalha.NaoEncontrado, "Barraca não encontrada.");

        var alugueis = await repository.ListarEncerradosAReceberAsync(barracaId, DateTime.UtcNow.AddDays(-7));
        return Resultado<List<AluguelResponse>>.Ok(alugueis.Select(a => ToResponse(a)).ToList());
    }

    public async Task<AluguelResponse?> ObterAsync(Guid id)
    {
        var aluguel = await repository.ObterPorIdAsync(id);
        return aluguel is null ? null : ToResponse(aluguel);
    }

    public async Task<Resultado<AluguelResponse>> FinalizarAsync(Guid id, Guid usuarioId, FinalizarAluguelRequest request)
    {
        var aluguel = await repository.ObterPorIdAsync(id);
        if (aluguel is null)
            return Resultado<AluguelResponse>.Erro(TipoFalha.NaoEncontrado, "Aluguel não encontrado.");
        if (aluguel.Status != StatusAluguel.Ativo)
            return Resultado<AluguelResponse>.Erro(TipoFalha.Conflito,
                $"Aluguel já está {EnumTextos.StatusAluguel[aluguel.Status]}.");

        // Valida antes de mexer no aluguel: falha deixa tudo como está.
        FormaPagamento? forma = null;
        if (Limpar(request.FormaPagamento) is not null)
        {
            if (!TryForma(request.FormaPagamento, out var f))
                return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, MensagemFormaInvalida);
            forma = f;
        }
        if (request.Recebido && forma is null && aluguel.FormaPagamento is null)
            return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, "Escolha a forma de pagamento.");

        var agora = DateTime.UtcNow;
        var jaRecebido = aluguel.PagoEm is not null && aluguel.ValorTotal is not null;
        aluguel.Status = StatusAluguel.Finalizado;
        aluguel.FinalizadoEm = agora;
        aluguel.EncerradoPorId = usuarioId;
        // Pago na criação: o valor cobrado não muda. Senão, o negociado com o cliente, ou o calculado
        // pela regra (até o pedido do cliente, se houve). Já recebido com valor gravado: também não muda.
        if (aluguel.PagarNoFim && !jaRecebido)
            aluguel.ValorTotal = request.ValorTotal
                ?? CalculoAluguel.ValorTotal(aluguel.Itens, aluguel.IniciadoEm, aluguel.FimDaCobranca(agora));
        if (forma is not null) aluguel.FormaPagamento = forma;
        if (request.Recebido) aluguel.PagoEm ??= agora;
        aluguel.AtualizadoEm = agora;

        await repository.AtualizarAsync(aluguel);
        return Resultado<AluguelResponse>.Ok(ToResponse(aluguel));
    }

    public async Task<Resultado<AluguelResponse>> CancelarAsync(Guid id, Guid usuarioId)
    {
        var aluguel = await repository.ObterPorIdAsync(id);
        if (aluguel is null)
            return Resultado<AluguelResponse>.Erro(TipoFalha.NaoEncontrado, "Aluguel não encontrado.");
        if (aluguel.Status != StatusAluguel.Ativo)
            return Resultado<AluguelResponse>.Erro(TipoFalha.Conflito,
                $"Aluguel já está {EnumTextos.StatusAluguel[aluguel.Status]}.");

        var agora = DateTime.UtcNow;
        aluguel.Status = StatusAluguel.Cancelado;
        aluguel.FinalizadoEm = agora;
        aluguel.EncerradoPorId = usuarioId;
        aluguel.ValorTotal = null;
        aluguel.AtualizadoEm = agora;

        await repository.AtualizarAsync(aluguel);
        return Resultado<AluguelResponse>.Ok(ToResponse(aluguel));
    }

    public Task<Resultado<AluguelResponse>> ReceberAsync(Guid id, FormaPagamentoRequest request) =>
        GravarPagamentoAsync(id, request, confirmaRecebimento: true);

    public Task<Resultado<AluguelResponse>> TrocarFormaPagamentoAsync(Guid id, FormaPagamentoRequest request) =>
        GravarPagamentoAsync(id, request, confirmaRecebimento: false);

    public async Task<Resultado<AluguelResponse>> TrocarTelefoneClienteAsync(Guid id, ClienteTelefoneRequest request)
    {
        var aluguel = await repository.ObterPorIdAsync(id);
        if (aluguel is null)
            return Resultado<AluguelResponse>.Erro(TipoFalha.NaoEncontrado, "Aluguel não encontrado.");

        aluguel.ClienteTelefone = Limpar(request.ClienteTelefone);
        aluguel.AtualizadoEm = DateTime.UtcNow;
        await repository.AtualizarAsync(aluguel);
        return Resultado<AluguelResponse>.Ok(ToResponse(aluguel));
    }

    private async Task<Resultado<AluguelResponse>> GravarPagamentoAsync(
        Guid id, FormaPagamentoRequest request, bool confirmaRecebimento)
    {
        var aluguel = await repository.ObterPorIdAsync(id);
        if (aluguel is null)
            return Resultado<AluguelResponse>.Erro(TipoFalha.NaoEncontrado, "Aluguel não encontrado.");
        if (aluguel.Status == StatusAluguel.Cancelado)
            return Resultado<AluguelResponse>.Erro(TipoFalha.Conflito, "Aluguel cancelado.");
        if (!TryForma(request.FormaPagamento, out var forma))
            return Resultado<AluguelResponse>.Erro(TipoFalha.Invalido, MensagemFormaInvalida);

        var agora = DateTime.UtcNow;
        aluguel.FormaPagamento = forma;
        // Receber de novo não muda a hora: vale o primeiro recebimento.
        if (confirmaRecebimento) aluguel.PagoEm ??= agora;
        aluguel.AtualizadoEm = agora;

        await repository.AtualizarAsync(aluguel);
        return Resultado<AluguelResponse>.Ok(ToResponse(aluguel));
    }

    public async Task<Resultado<AluguelResponse>> DesfazerPedidoEncerramentoAsync(Guid id)
    {
        var aluguel = await repository.ObterPorIdAsync(id);
        if (aluguel is null)
            return Resultado<AluguelResponse>.Erro(TipoFalha.NaoEncontrado, "Aluguel não encontrado.");
        if (aluguel.Status != StatusAluguel.Ativo)
            return Resultado<AluguelResponse>.Erro(TipoFalha.Conflito,
                $"Aluguel já está {EnumTextos.StatusAluguel[aluguel.Status]}.");

        if (aluguel.EncerramentoSolicitadoEm is not null)
        {
            aluguel.EncerramentoSolicitadoEm = null;
            aluguel.AtualizadoEm = DateTime.UtcNow;
            await repository.AtualizarAsync(aluguel);
        }
        return Resultado<AluguelResponse>.Ok(ToResponse(aluguel));
    }

    public async Task<Resultado<AluguelPublicoResponse>> ObterPublicoAsync(string codigoAcesso)
    {
        var (aluguel, falha) = await ObterAtivoPorCodigoAsync(codigoAcesso);
        if (aluguel is null)
            return Resultado<AluguelPublicoResponse>.Erro(falha!.Value.Tipo, falha.Value.Mensagem);

        var itens = aluguel.Itens.Select(i => new AluguelPublicoItemResponse(
            i.BarracaItem!.Nome, i.Quantidade, EnumTextos.Modalidade[i.Modalidade], i.DuracaoHoras, i.ValorUnitario)).ToList();

        return Resultado<AluguelPublicoResponse>.Ok(new AluguelPublicoResponse(
            aluguel.Barraca!.Nome, aluguel.Barraca.Praia, EnumTextos.StatusAluguel[aluguel.Status],
            aluguel.Modo == ModoPraia.Tranquila, aluguel.Latitude is not null, aluguel.EncerramentoSolicitadoEm, itens,
            PagamentoPublico.Montar(aluguel)));
    }

    public async Task<Resultado<bool>> RegistrarLocalizacaoAsync(string codigoAcesso, LocalizacaoRequest request)
    {
        var (aluguel, falha) = await ObterAtivoPorCodigoAsync(codigoAcesso);
        if (aluguel is null)
            return Resultado<bool>.Erro(falha!.Value.Tipo, falha.Value.Mensagem);
        if (aluguel.Modo != ModoPraia.Tranquila)
            return Resultado<bool>.Erro(TipoFalha.Conflito, "Este aluguel não usa a localização do cliente.");

        var agora = DateTime.UtcNow;
        aluguel.Latitude = request.Latitude;
        aluguel.Longitude = request.Longitude;
        aluguel.PrecisaoMetros = request.PrecisaoMetros;
        aluguel.LocalizacaoOrigem = OrigemLocalizacao.Cliente;
        aluguel.LocalizacaoEm = agora;
        aluguel.AtualizadoEm = agora;

        await repository.AtualizarAsync(aluguel);
        return Resultado<bool>.Ok(true);
    }

    public async Task<Resultado<bool>> PedirEncerramentoAsync(string codigoAcesso)
    {
        var (aluguel, falha) = await ObterAtivoPorCodigoAsync(codigoAcesso);
        if (aluguel is null)
            return Resultado<bool>.Erro(falha!.Value.Tipo, falha.Value.Mensagem);
        if (aluguel.Modo != ModoPraia.Tranquila)
            return Resultado<bool>.Erro(TipoFalha.Conflito, "Este aluguel não usa a página do cliente.");

        // Pedir de novo não muda a hora: vale o primeiro pedido (não dá para empurrar o fim).
        if (aluguel.EncerramentoSolicitadoEm is null)
        {
            var agora = DateTime.UtcNow;
            aluguel.EncerramentoSolicitadoEm = agora;
            aluguel.AtualizadoEm = agora;
            await repository.AtualizarAsync(aluguel);

            // Push para os celulares da barraca, enviado em segundo plano (ver Notificacoes/).
            notificacoes.Enfileirar(new AvisoPedidoEncerramento(aluguel.BarracaId, aluguel.Id, aluguel.ClienteNome));
        }
        return Resultado<bool>.Ok(true);
    }

    public async Task<Resultado<bool>> DesfazerPedidoEncerramentoAsync(string codigoAcesso)
    {
        var (aluguel, falha) = await ObterAtivoPorCodigoAsync(codigoAcesso);
        if (aluguel is null)
            return Resultado<bool>.Erro(falha!.Value.Tipo, falha.Value.Mensagem);

        if (aluguel.EncerramentoSolicitadoEm is not null)
        {
            aluguel.EncerramentoSolicitadoEm = null;
            aluguel.AtualizadoEm = DateTime.UtcNow;
            await repository.AtualizarAsync(aluguel);
        }
        return Resultado<bool>.Ok(true);
    }

    /// <summary>
    /// Busca o aluguel pelo código do link e só devolve se ainda estiver ativo.
    /// Código fora do formato nem vai ao banco: quem chuta códigos recebe 404 sem custo.
    /// </summary>
    private async Task<(Aluguel? Aluguel, (TipoFalha Tipo, string Mensagem)? Falha)> ObterAtivoPorCodigoAsync(string codigoAcesso)
    {
        if (!CodigoAcessoValido(codigoAcesso))
            return (null, (TipoFalha.NaoEncontrado, "Aluguel não encontrado."));

        var aluguel = await repository.ObterPorCodigoAcessoAsync(codigoAcesso);
        if (aluguel is null)
            return (null, (TipoFalha.NaoEncontrado, "Aluguel não encontrado."));
        if (aluguel.Status != StatusAluguel.Ativo)
            return (null, (TipoFalha.Expirado, "Este aluguel já foi encerrado."));
        return (aluguel, null);
    }

    /// <summary>Mesmo formato que <see cref="GerarCodigoAcessoAsync"/> gera.</summary>
    public static bool CodigoAcessoValido(string? codigo) =>
        codigo is { Length: TamanhoCodigo } && codigo.All(CaracteresCodigo.Contains);

    private async Task<string> GerarCodigoAcessoAsync()
    {
        // 57^10 combinações: colisão é improvável, mas confere mesmo assim.
        string codigo;
        do codigo = RandomNumberGenerator.GetString(CaracteresCodigo, TamanhoCodigo);
        while (await repository.CodigoAcessoExisteAsync(codigo));
        return codigo;
    }

    private string LinkCliente(string codigoAcesso) =>
        (config["Aluguel:LinkClienteBase"] ?? "").TrimEnd('/') + "/" + codigoAcesso;

    private static string? Limpar(string? texto) =>
        string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    private static string Descrever(BarracaPreco p) =>
        p.Modalidade == ModalidadeCobranca.Periodo ? $"período de {p.DuracaoHoras}h" : EnumTextos.Modalidade[p.Modalidade];

    private const string MensagemFormaInvalida = "Forma de pagamento inválida. Use: pix, dinheiro, cartao.";

    private static bool TryForma(string? texto, out FormaPagamento forma)
    {
        var encontrada = EnumTextos.FormaPagamento
            .Where(p => p.Value == texto?.Trim().ToLowerInvariant())
            .Select(p => (FormaPagamento?)p.Key)
            .FirstOrDefault();
        forma = encontrada ?? default;
        return encontrada is not null;
    }

    private AluguelResponse ToResponse(Aluguel a, List<string>? avisos = null)
    {
        // Ativo: quanto daria se finalizasse agora (ou até o pedido do cliente). Finalizado: o que
        // a regra deu (para comparar com o valor cobrado). Cancelado: não se aplica.
        decimal? calculado = a.Status == StatusAluguel.Cancelado
            ? null
            : CalculoAluguel.ValorTotal(a.Itens, a.IniciadoEm, a.FimDaCobranca(DateTime.UtcNow));

        var itens = a.Itens.Select(i => new AluguelItemResponse(
            i.Id, i.BarracaItemId, i.BarracaItem?.Nome ?? "", i.Quantidade,
            EnumTextos.Modalidade[i.Modalidade], i.DuracaoHoras, i.ValorTabela, i.ValorUnitario)).ToList();

        return new AluguelResponse(
            a.Id, a.BarracaId, a.CodigoAcesso, LinkCliente(a.CodigoAcesso),
            a.ClienteNome, a.ClienteTelefone, a.NumeroDoDia, EnumTextos.ModoPraia[a.Modo], EnumTextos.StatusAluguel[a.Status],
            a.Latitude, a.Longitude, a.PrecisaoMetros,
            a.LocalizacaoOrigem is null ? null : EnumTextos.OrigemLocalizacao[a.LocalizacaoOrigem.Value],
            a.LocalizacaoEm, a.IniciadoEm, a.FinalizadoEm, a.EncerramentoSolicitadoEm, a.ValorTotal, calculado,
            a.FormaPagamento is null ? null : EnumTextos.FormaPagamento[a.FormaPagamento.Value], a.PagarNoFim, a.PagoEm,
            itens, avisos ?? []);
    }
}
