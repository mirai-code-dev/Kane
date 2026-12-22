using FluentValidation;
using Kane.Common.Enums;

namespace Kane.Service.Features.Auctions.Search;

public sealed class Validator : AbstractValidator<Query>
{
    public Validator()
    {
        RuleFor(x => x.Text).MaximumLength(120);
        // Status desconhecido é erro de quem chama; ignorar em silêncio listaria tudo e esconderia o engano.
        RuleFor(x => x.Status).Must(s => s == Query.Sold || AuctionStatus.TryFromValue(s!, out _))
            .When(x => x.Status is not null)
            .WithMessage("Status inválido. Use Open, Closed ou Sold.");
    }
}
