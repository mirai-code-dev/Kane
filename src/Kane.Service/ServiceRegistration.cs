using FluentValidation;
using Kane.Service.Mediator.Behaviors;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Kane.Service;

public static class ServiceRegistration
{
    /// <summary>
    /// Registra o Mediator e o pipeline. A ordem é mecanismo, não preferência: o primeiro é o mais externo
    /// (guard → autorização → validação → transação → handler).
    /// </summary>
    public static TBuilder AddKaneService<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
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
                typeof(TransactionBehavior<,>),
            ];
        });
        return builder;
    }
}
