using FluentValidation;
using Kane.Service.Infrastructure;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Tests.Mediator;

public sealed record PublicQuery : IQuery<int>;

[AnonymousAccess]
public sealed record AnonymousQuery : IQuery<int>;

[RequirePermission("things.read")]
public sealed record ProtectedQuery : IQuery<int>;

[RequirePermission("things.read")]
[RequirePermission("things.write")]
public sealed record TwoPermissionsQuery : IQuery<int>;

[AnonymousAccess]
[RequirePermission("things.read")]
public sealed record ContradictoryQuery : IQuery<int>;

public sealed record NamedQuery(string? Name, int Age) : IQuery<int>;

public sealed class NamedQueryNameValidator : AbstractValidator<NamedQuery>
{
    public NamedQueryNameValidator() => RuleFor(x => x.Name).NotEmpty().WithMessage("Nome é obrigatório.");
}

public sealed class NamedQueryAgeValidator : AbstractValidator<NamedQuery>
{
    public NamedQueryAgeValidator() => RuleFor(x => x.Age).GreaterThan(0).WithMessage("Idade inválida.");
}

public sealed class FakeAuthenticationContext(bool isAuthenticated, params string[] permissions) : IAuthenticationContext
{
    public bool IsAuthenticated { get; } = isAuthenticated;
    public Guid? ParticipantId { get; } = isAuthenticated ? Guid.NewGuid() : null;
    public bool HasPermission(string permission) => permissions.Contains(permission);
}

/// <summary>Registra se o próximo elo do pipeline foi chamado.</summary>
public sealed class NextProbe<TMessage>(int result = 42) where TMessage : IMessage
{
    public int Calls { get; private set; }

    public MessageHandlerDelegate<TMessage, int> Delegate => (_, _) =>
    {
        Calls++;
        return ValueTask.FromResult(result);
    };
}
