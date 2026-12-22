using FluentValidation;
using FluentValidation.Results;
using Kane.Service.Exceptions;
using Mediator;

namespace Kane.Service.Mediator.Behaviors;

/// <summary>
/// Posição: antes da transação, para request inválido não abrir uma. Só age se o request tem Validator;
/// sem Validator passa direto.
/// </summary>
public sealed class ValidationBehavior<TMessage, TResponse>(IEnumerable<IValidator<TMessage>> validators) : IPipelineBehavior<TMessage, TResponse>
    where TMessage : IMessage
{
    public ValueTask<TResponse> Handle(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct) =>
        validators.Any() ? Validar(message, next, ct) : next(message, ct);

    private async ValueTask<TResponse> Validar(TMessage message, MessageHandlerDelegate<TMessage, TResponse> next, CancellationToken ct)
    {
        var context = new ValidationContext<TMessage>(message);
        var failures = new List<ValidationFailure>();
        foreach (var validator in validators)
            failures.AddRange((await validator.ValidateAsync(context, ct)).Errors);

        if (failures.Count > 0)
        {
            var errors = failures
                .GroupBy(f => f.PropertyName)
                .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).Distinct().ToArray());
            throw new ValidationErrorsException(errors);
        }

        return await next(message, ct);
    }
}
