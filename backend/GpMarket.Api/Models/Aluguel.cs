namespace GpMarket.Api.Models;

/// <summary>
/// Aluguel criado pelo dono da barraca. O app mostra um QR code com um link contendo
/// <see cref="CodigoAcesso"/>; o cliente lê, abre a página web e compartilha a localização.
/// </summary>
public class Aluguel
{
    public Guid Id { get; set; }
    public Guid BarracaId { get; set; }
    public Barraca? Barraca { get; set; }
    public string CodigoAcesso { get; set; } = string.Empty; // vai no link do QR; único
    public string? ClienteNome { get; set; }
    public string? ClienteTelefone { get; set; }
    /// <summary>"Cliente #07": recomeça todo dia (Brasília), por barraca. Null nos aluguéis antigos.</summary>
    public short? NumeroDoDia { get; set; }
    /// <summary>Modo da barraca quando o aluguel foi criado; nunca muda.</summary>
    public ModoPraia Modo { get; set; } = ModoPraia.Lotada;

    // Vazios até o cliente compartilhar a localização.
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? PrecisaoMetros { get; set; }
    public OrigemLocalizacao? LocalizacaoOrigem { get; set; }
    public DateTime? LocalizacaoEm { get; set; }

    public StatusAluguel Status { get; set; } = StatusAluguel.Ativo;
    public DateTime IniciadoEm { get; set; }
    public DateTime? FinalizadoEm { get; set; } // preenchido quando sai de Ativo

    // O cliente pediu pela página do QR para encerrar. Continua Ativo até o dono finalizar,
    // mas o tempo cobrado para aqui. Volta a null se o pedido for desfeito.
    public DateTime? EncerramentoSolicitadoEm { get; set; }
    public decimal? ValorTotal { get; set; } // calculado ao finalizar; o dono pode editar
    public FormaPagamento? FormaPagamento { get; set; }
    public bool PagarNoFim { get; set; } = true; // false = o cliente paga na hora de alugar
    public DateTime? PagoEm { get; set; } // quando o dono confirmou "Recebi"; vazio = a receber
    public DateTime CriadoEm { get; set; }
    public DateTime AtualizadoEm { get; set; }

    // Quem criou no app e quem finalizou/cancelou. Nulos nos aluguéis anteriores à V8.
    public Guid? CriadoPorId { get; set; }
    public Usuario? CriadoPor { get; set; }
    public Guid? EncerradoPorId { get; set; }
    public Usuario? EncerradoPor { get; set; }

    public List<AluguelItem> Itens { get; set; } = [];

    /// <summary>Até quando o tempo conta: o pedido do cliente, o fim do aluguel ou agora.</summary>
    public DateTime FimDaCobranca(DateTime agora) => EncerramentoSolicitadoEm ?? FinalizadoEm ?? agora;
}

/// <summary>Gravado no banco como 'ativo' / 'finalizado' / 'cancelado'.</summary>
public enum StatusAluguel
{
    Ativo,
    Finalizado,
    Cancelado
}

/// <summary>Gravado no banco como 'pix' / 'dinheiro' / 'cartao'.</summary>
public enum FormaPagamento
{
    Pix,
    Dinheiro,
    Cartao
}

/// <summary>Gravado no banco como 'cliente' / 'manual'.</summary>
public enum OrigemLocalizacao
{
    Cliente, // enviada pelo celular do cliente
    Manual   // marcada pelo dono no mapa (ainda não implementado)
}
