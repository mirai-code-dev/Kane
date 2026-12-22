using FluentValidation;

namespace Kane.Service.Features.Auctions.Create;

public sealed class Validator : AbstractValidator<Command>
{
    public const int MinDurationMinutes = 1;
    public const int MaxDurationMinutes = 24 * 60;

    public Validator()
    {
        // Os tamanhos espelham as colunas em AuctionConfiguration.
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.StartingPrice).GreaterThan(0);
        RuleFor(x => x.MinIncrement).GreaterThan(0);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(MinDurationMinutes, MaxDurationMinutes);
    }
}
