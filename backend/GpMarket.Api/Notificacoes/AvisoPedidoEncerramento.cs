namespace GpMarket.Api.Notificacoes;

/// <summary>O cliente pediu para encerrar: avisar os celulares da barraca.</summary>
public record AvisoPedidoEncerramento(Guid BarracaId, Guid AluguelId, string? ClienteNome);
