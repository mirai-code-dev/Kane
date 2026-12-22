using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Bids.List;

/// <summary>Os lances mais recentes do leilão (do último para o primeiro). Teto fixo: o resto do histórico chega ao vivo pelo SignalR.</summary>
[RequireRole(Roles.Participant)]
public sealed record Query(Guid AuctionId) : IQuery<IReadOnlyList<BidItem>>
{
    public const int Limit = 50;
}
