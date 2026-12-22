using Kane.Service.Services.Bots;

namespace Kane.Worker;

/// <summary>Roda o ciclo do bot de tempos em tempos. Ciclo que falha só loga e tenta no próximo.</summary>
public sealed class BotService(BotRunner runner, BotSettings settings, ILogger<BotService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(settings.TickSeconds));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { await runner.RunOnceAsync(Random.Shared, stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Ciclo do bot falhou; tenta de novo no próximo.");
                }
            }
        }
        catch (OperationCanceledException) { /* desligando */ }
    }
}
