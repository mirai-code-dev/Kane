namespace Kane.Service.Features.Auctions.Search;

public sealed record AuctionSummary(
    Guid Id,
    string Title,
    string? Description,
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
    Guid? LeaderParticipantId);
