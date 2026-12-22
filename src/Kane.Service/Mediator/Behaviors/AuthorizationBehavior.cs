using System.Reflection;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: depois do guard e antes da validação: sem permissão não se gasta nada. Nega por padrão: todo request precisa
/// declarar <c>[RequirePermission]</c> ou <c>[AnonymousAccess]</c>, assim esquecer o atributo falha alto em vez de abrir o caso de uso.
/// Autorização por dado (posso ver ESTE registro?) não é daqui: é regra do handler.
/// </summary>
public sealed class AuthorizationBehavior<TMessage, TResponse>(IAuthenticationContext auth) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    // Estático por TMessage fechado: a reflexão roda uma vez por tipo, não por request.
    private static readonly string[] Required =
        [.. typeof(TMessage).GetCustomAttributes<RequirePermissionAttribute>(inherit: false).Select(a => a.Permission)];
    private static readonly bool Anonymous = typeof(TMessage).IsDefined(typeof(AnonymousAccessAttribute), inherit: false);

    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        if (Anonymous && Required.Length > 0)
            throw new InternalException($"{typeof(TMessage).Name} declara [AnonymousAccess] e [RequirePermission] ao mesmo tempo.");

        if (Anonymous)
            return next(message, ct);

        if (Required.Length == 0)
            throw new InternalException($"{typeof(TMessage).Name} não declara [RequirePermission] nem [AnonymousAccess].");

        if (!auth.IsAuthenticated)
            throw new UnauthorizedException("Sessão ausente ou expirada.");

        foreach (var permission in Required)
        {
            if (!auth.HasPermission(permission))
                throw new ForbiddenException("Sem permissão para esta operação.");
        }

        return next(message, ct);
    }
}
