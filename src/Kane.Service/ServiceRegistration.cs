using FluentValidation;
using Kane.Service.Services.Participants;
using Kane.Service.Services.Sessions;
using Kane.Service.Mediator.Behaviors;
using Kane.Service.Mediator.Idempotency;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kane.Service;

public static class ServiceRegistration
{
    /// <summary>
    /// Registra o Mediator e o pipeline. A ordem é mecanismo, não preferência: o primeiro é o mais externo
    /// (guard → autorização → validação → idempotência em memória → transação → idempotência no banco → handler).
    /// </summary>
    public static TBuilder AddKaneService<TBuilder>(this TBuilder builder, SessionSettings? session = null)
        where TBuilder : IHostApplicationBuilder
    {
        session ??= new SessionSettings();
        session.EnsureValid();
        builder.Services.AddSingleton(session);
        builder.Services.AddSingleton<IDisplayNameGenerator, DisplayNameGenerator>();
        builder.Services.AddSingleton<IIdempotencyReservations, InMemoryIdempotencyReservations>();
        builder.Services.AddValidatorsFromAssembly(typeof(ServiceRegistration).Assembly);
        builder.Services.AddMediator(options =>
        {
            // Scoped: o TransactionBehavior recebe o DbContext, que é scoped.
            options.ServiceLifetime = ServiceLifetime.Scoped;
            options.PipelineBehaviors =
            [
                typeof(NestedRequestGuardBehavior<,>),
                typeof(AuthorizationBehavior<,>),
                typeof(ValidationBehavior<,>),
                typeof(InMemoryIdempotentBehavior<,>),
                typeof(TransactionBehavior<,>),
                typeof(DatabaseIdempotentBehavior<,>),
            ];
        });
        return builder;
    }
}
