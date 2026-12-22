using Kane.Common.Constantes;
using Mediator;
using Kane.Service.Mediator.Authorization;

namespace Kane.Service.Features.Auctions.Get;

/// <summary>Um leilão com o necessário para a tela dele: nomes de quem criou e de quem lidera, e quantos lances há.</summary>
[RequireRole(Roles.Participant)]
public sealed record Query(Guid Id) : IQuery<Response>;
