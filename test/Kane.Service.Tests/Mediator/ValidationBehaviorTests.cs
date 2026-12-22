using FluentValidation;
using Kane.Service.Exceptions;
using Kane.Service.Mediator.Behaviors;

namespace Kane.Service.Tests.Mediator;

public class ValidationBehaviorTests
{
    private static ValueTask<int> Run(NamedQuery message, NextProbe<NamedQuery> next, params IValidator<NamedQuery>[] validators) =>
        new ValidationBehavior<NamedQuery, int>(validators).Handle(message, next.Delegate, CancellationToken.None);

    [Fact]
    public async Task Without_validators_passes_straight_through()
    {
        var next = new NextProbe<NamedQuery>();
        await Run(new NamedQuery(null, 0), next);
        Assert.Equal(1, next.Calls);
    }

    [Fact]
    public async Task Valid_request_reaches_the_handler()
    {
        var next = new NextProbe<NamedQuery>();
        await Run(new NamedQuery("Ana", 30), next, new NamedQueryNameValidator(), new NamedQueryAgeValidator());
        Assert.Equal(1, next.Calls);
    }

    [Fact]
    public async Task Invalid_request_is_400_with_errors_grouped_by_field_and_never_reaches_the_handler()
    {
        var next = new NextProbe<NamedQuery>();
        var ex = await Assert.ThrowsAsync<ValidationErrorsException>(async () =>
            await Run(new NamedQuery("", 0), next, new NamedQueryNameValidator(), new NamedQueryAgeValidator()));

        Assert.Equal(400, ex.StatusCode);
        Assert.Equal(["Nome é obrigatório."], ex.Errors[nameof(NamedQuery.Name)]);
        Assert.Equal(["Idade inválida."], ex.Errors[nameof(NamedQuery.Age)]);
        Assert.Equal(0, next.Calls);
    }
}
