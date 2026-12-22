using Kane.Service.Exceptions;
using Kane.Service.Mediator.Idempotency;
using Mediator;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: logo ANTES da transação, para barrar a duplicata sem abrir conexão. Primeiro nível da idempotência.
/// Duplicata que chega enquanto o primeiro ainda roda vira 409 (tente de novo); duplicata depois de pronto recebe a
/// mesma resposta. Falhou: libera a chave. Só age em request que declara <see cref="IIdempotentRequest"/>.
/// </summary>
public sealed class InMemoryIdempotentBehavior<TMessage, TResponse>(IIdempotencyReservations reservations) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct) =>
        message is IIdempotentRequest request ? Executar(request.IdempotencyKey, message, next, ct) : next(message, ct);

    private async ValueTask<TResponse> Executar(Guid key, TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        if (!reservations.TryReserve(key, out var existing))
        {
            return existing is TResponse done
                ? done
                : throw new ConflictException("Esta operação já está em andamento. Tente de novo em instantes.");
        }

        try
        {
            var response = await next(message, ct);
            reservations.Complete(key, response!);
            return response;
        }
        catch
        {
            reservations.Release(key);
            throw;
        }
    }
}
