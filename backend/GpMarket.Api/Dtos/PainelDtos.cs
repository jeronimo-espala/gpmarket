namespace GpMarket.Api.Dtos;

// ---------- Painel web do dono (só leitura) ----------

public record PainelBarracaResponse(Guid Id, string Nome, string Praia, string Cidade, bool Ativa);

public record PainelPessoa(Guid Id, string Nome);

public record PainelItemResumo(string Nome, int Quantidade, string Modalidade, int? DuracaoHoras);

public record PainelOcupacao(string Nome, int Alugadas, int Total);

public record HojeResumo(
    decimal RecebidoHoje, int FinalizadosHoje, int CanceladosHoje, int NaRua, decimal EmAndamento,
    List<PainelOcupacao> UnidadesNaRua);

public record NaRuaLinha(
    Guid Id, DateTime IniciadoEm, string? Cliente, List<PainelItemResumo> Itens, decimal ValorAteAgora,
    DateTime? EncerramentoSolicitadoEm, PainelPessoa? CriadoPor);

/// <summary>Cancelado: valores nulos e desconto 0.</summary>
public record EncerradoLinha(
    Guid Id, string Status, DateTime IniciadoEm, DateTime FinalizadoEm, List<PainelItemResumo> Itens,
    decimal? ValorTotal, decimal? ValorCalculado, decimal? ValorTabela, decimal Desconto,
    PainelPessoa? CriadoPor, PainelPessoa? EncerradoPor);

public record HojeResponse(HojeResumo Resumo, List<NaRuaLinha> NaRua, List<EncerradoLinha> EncerradosHoje, DateTime AtualizadoEm);

public record FinanceiroTotal(decimal Recebido, int Alugueis, int Cancelados, decimal TicketMedio, decimal Descontos);

public record FinanceiroDia(DateOnly Data, decimal Recebido, int Alugueis);

public record FinanceiroItem(string Nome, int Unidades, decimal Recebido);

public record FinanceiroModalidade(string Modalidade, decimal Recebido);

/// <summary>UsuarioId null = aluguéis anteriores ao registro de autoria ("Não registrado").</summary>
public record FinanceiroAjudante(Guid? UsuarioId, string Nome, string? Papel, int Alugou, decimal Recebeu, int Cancelou);

public record FinanceiroResponse(
    DateOnly De, DateOnly Ate, FinanceiroTotal Total, List<FinanceiroDia> PorDia, List<FinanceiroItem> PorItem,
    List<FinanceiroModalidade> PorModalidade, List<FinanceiroAjudante> PorAjudante);
