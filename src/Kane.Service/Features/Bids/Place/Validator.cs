using FluentValidation;
using Kane.Common.Constantes;

namespace Kane.Service.Features.Bids.Place;

public sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(x => x.AuctionId).NotEmpty();
        RuleFor(x => x.Amount).InclusiveBetween(1, Creditos.ValorMaximo);
        RuleFor(x => x.MaxAmount).LessThanOrEqualTo(Creditos.ValorMaximo);
        RuleFor(x => x.MaxAmount).GreaterThanOrEqualTo(x => x.Amount).When(x => x.MaxAmount is not null)
            .WithMessage("O teto do lance automático não pode ser menor que o lance.");
        // Esquecer de derivar a chave na borda falha alto em vez de desligar a idempotência em silêncio.
        RuleFor(x => x.IdempotencyKey).NotEqual(Guid.Empty);
    }
}
