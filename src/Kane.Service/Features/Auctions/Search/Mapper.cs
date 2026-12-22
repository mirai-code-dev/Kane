using Kane.Database.Entities;

namespace Kane.Service.Features.Auctions.Search;

/// <summary>À mão: o resumo tem conta (o próximo lance mínimo), então Mapperly não ajuda.</summary>
public static class Mapper
{
    public static AuctionSummary ToSummary(Auction a) => new(
        a.Id, a.Title, a.Description, a.Category.Value, a.Condition.Value, a.StartingPrice, a.MinIncrement, a.CurrentBidAmount, a.NextMinimumBid(),
        a.EndsAt, a.AntiSnipingWindowSeconds, a.AntiSnipingExtensionSeconds, a.ExtensionsLeft, a.Status.Value, a.CreatorParticipantId, a.LeaderParticipantId);
}
