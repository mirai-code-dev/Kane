namespace Kane.Service.Features.Auctions.Create;

public sealed record Response(
    Guid Id,
    string Title,
    string? Description,
    string Category,
    string Condition,
    long StartingPrice,
    long MinIncrement,
    DateTimeOffset EndsAt,
    int AntiSnipingWindowSeconds,
    int AntiSnipingExtensionSeconds,
    int MaxExtensions,
    Guid CreatorParticipantId,
    string Status);
