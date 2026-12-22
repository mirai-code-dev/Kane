using Kane.Database;
using Kane.Database.Extensions;
using Kane.Service.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: a última camada antes do handler. Escrita = Command (abre transação), leitura = Query (passa direto).
/// É o único <c>SaveChanges</c> do caso de uso, logo o ponto onde as colunas de auditoria são preenchidas.
/// A idempotência e o outbox entram por fora/dentro deste behavior quando as fatias que precisam deles chegarem.
/// </summary>
public sealed class TransactionBehavior<TMessage, TResponse>(KaneDbContext db) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct) =>
        message is IBaseCommand ? Executar(message, next, ct) : next(message, ct);

    private async ValueTask<TResponse> Executar(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var response = await next(message, ct);
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return response;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // Outra transação mudou a mesma linha (RowVersion): o cliente relê e tenta de novo.
            throw new ConflictException("Outra operação alterou estes dados primeiro. Tente de novo.", ex);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            throw new ConflictException("Este registro já existe.", ex);
        }
    }
}
