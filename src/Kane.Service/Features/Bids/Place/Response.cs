namespace Kane.Service.Features.Bids.Place;

/// <param name="EndsAt">Fim do leilão depois do lance: o anti-sniping pode ter empurrado.</param>
public sealed record Response(
    Guid BidId,
    Guid AuctionId,
    long Amount,
    DateTimeOffset PlacedAt,
    DateTimeOffset EndsAt,
    long AvailableCredits);
