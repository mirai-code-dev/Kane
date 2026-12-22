namespace Kane.Service.Events;

/// <summary>Eventos que os casos de uso publicam pelo outbox. O Api os entrega por SignalR.</summary>
/// <param name="EndsAt">Fim do leilão depois do lance: o anti-sniping pode ter empurrado.</param>
public sealed record BidPlacedEvent(
    Guid AuctionId,
    Guid BidId,
    long Amount,
    Guid LeaderParticipantId,
    string LeaderDisplayName,
    DateTimeOffset PlacedAt,
    DateTimeOffset EndsAt);

/// <summary>Só para quem perdeu a liderança.</summary>
public sealed record OutbidEvent(Guid ParticipantId, Guid AuctionId, long YourAmount, long NewAmount);

public sealed record AuctionClosedEvent(Guid AuctionId, Guid? WinnerParticipantId, long? WinningAmount, DateTimeOffset ClosedAt);
