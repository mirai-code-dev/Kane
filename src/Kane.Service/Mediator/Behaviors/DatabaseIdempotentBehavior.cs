using System.Text.Json;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Events;
using Kane.Service.Mediator.Idempotency;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: DENTRO da transação (depois do <c>TransactionBehavior</c>), para a chave e a resposta entrarem no mesmo commit
/// do efeito. Rollback desfaz a chave junto, e a retentativa roda normal. Segundo nível: dura ~8 dias e sobrevive a
/// reinício e a outras instâncias. Chave já gravada: o handler não roda e a resposta guardada é devolvida.
/// Duas execuções simultâneas em instâncias diferentes: a segunda bate no índice único e vira 409.
/// </summary>
public sealed class DatabaseIdempotentBehavior<TMessage, TResponse>(KaneDbContext db) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct) =>
        message is IIdempotentRequest request ? Executar(request.IdempotencyKey, message, next, ct) : next(message, ct);

    private async ValueTask<TResponse> Executar(Guid key, TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        var saved = await db.IdempotencyRecords.AsNoTracking().Where(r => r.Key == key).Select(r => r.Response).SingleOrDefaultAsync(ct);
        if (saved is not null)
            return JsonSerializer.Deserialize<TResponse>(saved, OutboxExtensions.Json)!;

        var response = await next(message, ct);
        db.IdempotencyRecords.Add(new IdempotencyRecord { Key = key, Response = JsonSerializer.Serialize(response, OutboxExtensions.Json) });
        return response;
    }
}
