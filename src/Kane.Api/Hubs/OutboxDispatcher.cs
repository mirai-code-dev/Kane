using System.Text.Json;
using Kane.Database;
using Kane.Service.Events;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace Kane.Api.Hubs;

/// <summary>
/// Entrega pelo menos uma vez: se cair entre o envio e a gravação de <c>ProcessedAt</c>, a mensagem sai de novo; o consumidor tolera (o
/// <c>BidId</c> identifica o lance).
/// Pressupõe UMA instância do Api; com várias, o caminho é backplane (Redis ou Azure SignalR) e reivindicação das mensagens no banco.
/// </summary>
public sealed class OutboxDispatcher(IServiceScopeFactory scopes, IHubContext<AuctionsHub> hub, TimeProvider clock, ILogger<OutboxDispatcher> logger)
    : BackgroundService
{
    public const int MaxAttempts = 5;
    private const int BatchSize = 50;
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try { await DispatchAsync(stoppingToken); }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Ciclo do outbox falhou; tenta de novo no próximo.");
                }
            }
        }
        catch (OperationCanceledException) { /* desligando */ }
    }

    private async Task DispatchAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();

        // Ordem do Id (SequentialGuid, em milissegundos): na prática, a ordem em que aconteceram; no mesmo milissegundo não é garantida
        // (se o cliente precisar de ordem estrita por leilão, vira número de sequência).
        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null && m.Attempts < MaxAttempts)
            .OrderBy(m => m.Id)
            .Take(BatchSize)
            .ToListAsync(ct);
        if (pending.Count == 0)
            return;

        foreach (var message in pending)
        {
            try
            {
                await DeliverAsync(message.Type, message.Payload, ct);
                message.ProcessedAt = clock.GetUtcNow();
                await db.SaveChangesAsync(ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                message.Attempts++;
                logger.LogWarning(ex, "Entrega do evento {Type} ({Id}) falhou, tentativa {Attempts}.", message.Type, message.Id, message.Attempts);
                await db.SaveChangesAsync(ct);
            }
        }
    }

    private Task DeliverAsync(string type, string payload, CancellationToken ct)
    {
        switch (type)
        {
            case nameof(BidPlacedEvent):
                var bid = Read<BidPlacedEvent>(payload);
                return hub.Clients.Group(AuctionsHub.Group(bid.AuctionId)).SendAsync("BidPlaced", bid, ct);
            case nameof(AuctionClosedEvent):
                var closed = Read<AuctionClosedEvent>(payload);
                return hub.Clients.Group(AuctionsHub.Group(closed.AuctionId)).SendAsync("AuctionClosed", closed, ct);
            case nameof(QuestionAskedEvent):
                var asked = Read<QuestionAskedEvent>(payload);
                return hub.Clients.Group(AuctionsHub.Group(asked.AuctionId)).SendAsync("QuestionAsked", asked, ct);
            case nameof(QuestionAnsweredEvent):
                var answered = Read<QuestionAnsweredEvent>(payload);
                return hub.Clients.Group(AuctionsHub.Group(answered.AuctionId)).SendAsync("QuestionAnswered", answered, ct);
            case nameof(OutbidEvent):
                var outbid = Read<OutbidEvent>(payload);
                return hub.Clients.User(outbid.ParticipantId.ToString()).SendAsync("Outbid", outbid, ct);
            default:
                // Tipo desconhecido não some em silêncio: vira tentativa falha e fica visível no log e na tabela.
                throw new InvalidOperationException($"Evento sem entrega definida: {type}.");
        }
    }

    private static T Read<T>(string payload) => JsonSerializer.Deserialize<T>(payload, OutboxExtensions.Json)!;
}
