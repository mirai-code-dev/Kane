namespace Kane.Service.Features.Bots.Prepare;

public sealed record BotInfo(Guid Id, long AvailableCredits);

public sealed record Response(IReadOnlyList<BotInfo> Bots);
