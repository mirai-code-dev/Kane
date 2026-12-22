using Kane.Database.Entities;

namespace Kane.Service.Features.Auctions.Get;

/// <summary>À mão: tem nome de outras tabelas e conta (próximo lance mínimo, prorrogações restantes).</summary>
public static class Mapper
{
    public static Response ToResponse(Auction a, string creatorName, string? leaderName, int bidCount) => new(
        a.Id, a.Title, a.Description, a.Category.Value, a.Condition.Value, a.StartingPrice, a.MinIncrement, a.CurrentBidAmount, a.NextMinimumBid(), a.EndsAt,
        a.AntiSnipingWindowSeconds, a.AntiSnipingExtensionSeconds, a.ExtensionsLeft, a.Status.Value,
        a.CreatorParticipantId, creatorName, a.LeaderParticipantId, leaderName, bidCount, a.ClosedAt);
}
