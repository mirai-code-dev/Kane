namespace Kane.Service.Features.Bids.List;

public sealed record BidItem(Guid Id, long Amount, Guid ParticipantId, string DisplayName, DateTimeOffset PlacedAt, bool IsAuto);
