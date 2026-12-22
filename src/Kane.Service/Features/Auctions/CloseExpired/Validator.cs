using FluentValidation;

namespace Kane.Service.Features.Auctions.CloseExpired;

public sealed class Validator : AbstractValidator<Command>
{
    public Validator() => RuleFor(x => x.BatchSize).InclusiveBetween(1, 500);
}
