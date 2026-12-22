namespace Kane.Service.Features.Auctions.Get;

public sealed record Response(
    Guid Id,
    string Title,
    string? Description,
    string Category,
    string Condition,
    long StartingPrice,
    long MinIncrement,
    long? CurrentBidAmount,
    long NextMinimumBid,
    DateTimeOffset EndsAt,
    int AntiSnipingWindowSeconds,
    int AntiSnipingExtensionSeconds,
    int ExtensionsLeft,
    string Status,
    Guid CreatorParticipantId,
    string CreatorDisplayName,
    Guid? LeaderParticipantId,
    string? LeaderDisplayName,
    int BidCount,
    DateTimeOffset? ClosedAt);
