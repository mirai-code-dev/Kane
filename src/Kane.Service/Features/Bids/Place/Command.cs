using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Bids.Place;

/// <summary>Dá um lance. Quem dá é o participante da sessão; o relógio é sempre o do servidor.</summary>
[RequireRole(Roles.Participant)]
public sealed record Command(Guid AuctionId, long Amount) : ICommand<Response>;
