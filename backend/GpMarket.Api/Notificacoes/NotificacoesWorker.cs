namespace GpMarket.Api.Notificacoes;

/// <summary>
/// Envia os avisos da <see cref="IFilaNotificacoes"/> em segundo plano, um escopo (e um
/// DbContext) por aviso. Erro no envio só vai para o log: o pedido do cliente já foi salvo.
/// </summary>
public class NotificacoesWorker(
    IFilaNotificacoes fila, IServiceScopeFactory escopos, ILogger<NotificacoesWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await foreach (var aviso in fila.Leitor.ReadAllAsync(ct))
        {
            try
            {
                using var escopo = escopos.CreateScope();
                var notificador = escopo.ServiceProvider.GetRequiredService<NotificadorPedidoEncerramento>();
                await notificador.NotificarAsync(aviso, ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Falha ao enviar o push do pedido de encerramento do aluguel {AluguelId}", aviso.AluguelId);
            }
        }
    }
}
