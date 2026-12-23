using FluentValidation;
using Kane.Common.Constantes;
using Kane.Common.Enums;

namespace Kane.Service.Features.Auctions.Create;

public sealed class Validator : AbstractValidator<Command>
{
    public const int MinDurationMinutes = 1;
    public const int MaxDurationMinutes = 24 * 60;
    public const int MaxAntiSnipingSeconds = 600;
    public const int MaxExtensionsLimit = 100;

    public Validator()
    {
        // Os tamanhos espelham as colunas em AuctionConfiguration.
        RuleFor(x => x.Title).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.Category).Must(c => AuctionCategory.TryFromValue(c!, out _)).When(x => x.Category is not null)
            .WithMessage("Categoria inválida.");
        RuleFor(x => x.Condition).Must(c => ItemCondition.TryFromValue(c!, out _)).When(x => x.Condition is not null)
            .WithMessage("Condição inválida.");
        RuleFor(x => x.StartingPrice).InclusiveBetween(1, Creditos.ValorMaximo);
        RuleFor(x => x.MinIncrement).InclusiveBetween(1, Creditos.ValorMaximo);
        RuleFor(x => x.DurationMinutes).InclusiveBetween(MinDurationMinutes, MaxDurationMinutes);
        RuleFor(x => x.AntiSnipingWindowSeconds).InclusiveBetween(0, MaxAntiSnipingSeconds);
        RuleFor(x => x.AntiSnipingExtensionSeconds).InclusiveBetween(0, MaxAntiSnipingSeconds);
        RuleFor(x => x.MaxExtensions).InclusiveBetween(0, MaxExtensionsLimit);
        // Janela sem extensão (ou o inverso) não faz nada: ou os dois ligam, ou os dois desligam.
        RuleFor(x => x).Must(x => (x.AntiSnipingWindowSeconds == 0) == (x.AntiSnipingExtensionSeconds == 0))
            .WithName(nameof(Command.AntiSnipingExtensionSeconds))
            .WithMessage("Janela e extensão do anti-sniping devem ser ambas zero ou ambas positivas.");
    }
}
