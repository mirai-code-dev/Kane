using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Questions.Answer;

[RequireRole(Roles.Participant)]
public sealed record Command(Guid AuctionId, Guid QuestionId, string Text) : ICommand<Response>;
