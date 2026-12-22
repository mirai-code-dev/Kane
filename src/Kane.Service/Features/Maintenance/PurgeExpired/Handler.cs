using Kane.Database;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Maintenance.PurgeExpired;

public sealed class Handler(KaneDbContext db, TimeProvider clock) : ICommandHandler<Command, Response>
{
    /// <summary>A chave só protege enquanto uma retentativa é plausível; depois disso é peso morto.</summary>
    public static readonly TimeSpan IdempotencyRetention = TimeSpan.FromDays(8);

    /// <summary>Só se apaga o que JÁ foi entregue; pendente e com falha ficam, são o rastro para investigar.</summary>
    public static readonly TimeSpan OutboxRetention = TimeSpan.FromDays(7);

    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var idempotencyLimit = now - IdempotencyRetention;
        var outboxLimit = now - OutboxRetention;

        var keys = await db.IdempotencyRecords.Where(r => r.CreatedAt < idempotencyLimit).ExecuteDeleteAsync(ct);
        var messages = await db.OutboxMessages.Where(m => m.ProcessedAt != null && m.ProcessedAt < outboxLimit).ExecuteDeleteAsync(ct);
        return new Response(keys, messages);
    }
}
