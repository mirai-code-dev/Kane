namespace Kane.Service.Features.Questions.Answer;

public sealed record Response(Guid Id, Guid AuctionId, string Answer, DateTimeOffset AnsweredAt);
