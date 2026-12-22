using Kane.Service.Exceptions;
using Mediator;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: o mais externo de todos, antes de abrir qualquer coisa. Handler nunca chama handler:
/// lógica comum vira focused service. O estado fica num tipo NÃO genérico, senão cada TMessage teria a sua própria flag.
/// </summary>
public sealed class NestedRequestGuardBehavior<TMessage, TResponse> : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public async ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        if (NestedRequestScope.Active.Value)
            throw new InternalException($"{typeof(TMessage).Name} foi enviado de dentro de outro request. Extraia a lógica comum para um focused service.");

        NestedRequestScope.Active.Value = true;
        try
        {
            return await next(message, ct);
        }
        finally
        {
            NestedRequestScope.Active.Value = false;
        }
    }
}

internal static class NestedRequestScope
{
    public static readonly AsyncLocal<bool> Active = new();
}
