using Kane.Common.Constantes;
using Mediator;
using Kane.Service.Mediator.Authorization;

namespace Kane.Service.Features.Auctions.Get;

[RequireRole(Roles.Participant)]
public sealed record Query(Guid Id) : IQuery<Response>;
