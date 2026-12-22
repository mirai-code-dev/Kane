using System.Reflection;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: depois do guard e antes da validação: sem cargo não se gasta nada. Nega por padrão: todo request precisa
/// declarar <c>[RequireRole]</c> ou <c>[AnonymousAccess]</c>, assim esquecer o atributo falha alto em vez de abrir o caso de uso.
/// Autorização por dado (posso ver ESTE registro?) não é daqui: é regra do handler.
/// </summary>
public sealed class AuthorizationBehavior<TMessage, TResponse>(IAuthenticationContext auth) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    // Estático por TMessage fechado: a reflexão roda uma vez por tipo, não por request.
    private static readonly RequireRoleAttribute? Required = typeof(TMessage).GetCustomAttribute<RequireRoleAttribute>(inherit: false);
    private static readonly bool Anonymous = typeof(TMessage).IsDefined(typeof(AnonymousAccessAttribute), inherit: false);

    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        if (Anonymous && Required is not null)
            throw new InternalException($"{typeof(TMessage).Name} declara [AnonymousAccess] e [RequireRole] ao mesmo tempo.");

        if (Anonymous)
            return next(message, ct);

        if (Required is null)
            throw new InternalException($"{typeof(TMessage).Name} não declara [RequireRole] nem [AnonymousAccess].");

        if (!auth.IsAuthenticated)
            throw new UnauthorizedException("Sessão ausente ou expirada.");

        if (!Required.Roles.Any(auth.HasRole))
            throw new ForbiddenException("Sem permissão para esta operação.");

        return next(message, ct);
    }
}
