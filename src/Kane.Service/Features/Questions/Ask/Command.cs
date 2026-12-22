using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Questions.Ask;

[RequireRole(Roles.Participant)]
public sealed record Command(Guid AuctionId, string Text) : ICommand<Response>;
