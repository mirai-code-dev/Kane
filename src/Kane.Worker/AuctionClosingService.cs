using Kane.Service.Features.Auctions.CloseExpired;
using Mediator;

namespace Kane.Worker;

/// <summary>Varre os leilões vencidos a cada ciclo. Um ciclo que falha (por exemplo, conflito com um lance) só loga e tenta no próximo.</summary>
public sealed class AuctionClosingService(IServiceScopeFactory scopes, ILogger<AuctionClosingService> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                // Um escopo por ciclo: DbContext e contexto de autenticação são scoped.
                await using var scope = scopes.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Command(), stoppingToken);
                if (result.Closed > 0)
                    logger.LogInformation("Leilões encerrados: {Closed}", result.Closed);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning(ex, "Ciclo de encerramento falhou; tenta de novo no próximo.");
            }
        }
        while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct)
    {
        try { return await timer.WaitForNextTickAsync(ct); }
        catch (OperationCanceledException) { return false; }
    }
}
