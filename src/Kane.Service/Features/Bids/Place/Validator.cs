using FluentValidation;

namespace Kane.Service.Features.Bids.Place;

public sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(x => x.AuctionId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
    }
}
