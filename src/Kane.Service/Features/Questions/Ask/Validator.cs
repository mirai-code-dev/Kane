using FluentValidation;
using Kane.Database.Configurations;

namespace Kane.Service.Features.Questions.Ask;

public sealed class Validator : AbstractValidator<Command>
{
    public Validator()
    {
        RuleFor(x => x.AuctionId).NotEmpty();
        RuleFor(x => x.Text).NotEmpty().MaximumLength(QuestionConfiguration.MaxTextLength);
    }
}
