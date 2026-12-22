namespace Kane.Service.Events;

/// <param name="EndsAt">Fim do leilão depois do lance: o anti-sniping pode ter empurrado.</param>
public sealed record BidPlacedEvent(
    Guid AuctionId,
    Guid BidId,
    long Amount,
    Guid LeaderParticipantId,
    string LeaderDisplayName,
    DateTimeOffset PlacedAt,
    DateTimeOffset EndsAt);

public sealed record OutbidEvent(Guid ParticipantId, Guid AuctionId, long YourAmount, long NewAmount);

public sealed record AuctionClosedEvent(Guid AuctionId, Guid? WinnerParticipantId, long? WinningAmount, DateTimeOffset ClosedAt);
