namespace Kane.Service.Features.Questions.Ask;

public sealed record Response(Guid Id, Guid AuctionId, string Text, DateTimeOffset CreatedAt);
