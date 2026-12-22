using Kane.Service.Features.Maintenance.PurgeExpired;
using Mediator;

namespace Kane.Worker;

/// <summary>Expurgo de hora em hora. Não roda na subida de propósito: reiniciar o Worker não deve disparar trabalho pesado.</summary>
public sealed class MaintenanceService(IServiceScopeFactory scopes, ILogger<MaintenanceService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Command(), stoppingToken);
                    logger.LogInformation("Expurgo: {Keys} chaves de idempotência e {Messages} eventos do outbox.", result.IdempotencyKeysRemoved, result.OutboxMessagesRemoved);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Expurgo falhou; tenta de novo na próxima hora.");
                }
            }
        }
        catch (OperationCanceledException) { /* desligando */ }
    }
}
