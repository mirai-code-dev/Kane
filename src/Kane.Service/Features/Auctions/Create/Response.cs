namespace Kane.Service.Features.Auctions.Create;

public sealed record Response(
    Guid Id,
    string Title,
    string? Description,
    long StartingPrice,
    long MinIncrement,
    DateTimeOffset EndsAt,
    int AntiSnipingWindowSeconds,
    int AntiSnipingExtensionSeconds,
    int MaxExtensions,
    Guid CreatorParticipantId,
    string Status);
