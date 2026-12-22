namespace Kane.Service.Features.Auctions.Create;

public sealed record Response(
    Guid Id,
    string Title,
    string? Description,
    long StartingPrice,
    long MinIncrement,
    DateTimeOffset EndsAt,
    string Status);
