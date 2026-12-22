using FluentValidation;

namespace Kane.Service.Features.Bots.Prepare;

public sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(x => x.Count).InclusiveBetween(1, 50);
        RuleFor(x => x.Credits).GreaterThan(0);
        RuleFor(x => x.RefillBelow).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.Credits);
    }
}
