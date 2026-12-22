using Kane.Common.Enums;
using Kane.Database.Entities;
using Riok.Mapperly.Abstractions;

namespace Kane.Service.Features.Auctions.Create;

[Mapper]
public static partial class Mapper
{
    public static Auction ToEntity(Command command, Guid creatorId, DateTimeOffset now) => new()
    {
        CreatorParticipantId = creatorId,
        AntiSnipingWindowSeconds = command.AntiSnipingWindowSeconds,
        AntiSnipingExtensionSeconds = command.AntiSnipingExtensionSeconds,
        MaxExtensions = command.MaxExtensions,
        Title = command.Title.Trim(),
        Description = string.IsNullOrWhiteSpace(command.Description) ? null : command.Description.Trim(),
        Category = command.Category is null ? AuctionCategory.Other : AuctionCategory.FromValue(command.Category),
        Condition = command.Condition is null ? ItemCondition.Good : ItemCondition.FromValue(command.Condition),
        StartingPrice = command.StartingPrice,
        MinIncrement = command.MinIncrement,
        EndsAt = now.AddMinutes(command.DurationMinutes),
    };

    // Leilão recém-criado: lance, líder e encerramento ainda não existem, e o resto é interno.
    [MapperIgnoreSource(nameof(Auction.CurrentBidAmount))]
    [MapperIgnoreSource(nameof(Auction.LeaderMaxBid))]
    [MapperIgnoreSource(nameof(Auction.CreatorParticipant))]
    [MapperIgnoreSource(nameof(Auction.LeaderParticipantId))]
    [MapperIgnoreSource(nameof(Auction.LeaderParticipant))]
    [MapperIgnoreSource(nameof(Auction.ClosedAt))]
    [MapperIgnoreSource(nameof(Auction.ExtensionsUsed))]
    [MapperIgnoreSource(nameof(Auction.ExtensionsLeft))]
    [MapperIgnoreSource(nameof(Auction.RowVersion))]
    [MapperIgnoreSource(nameof(Auction.CreatedAt))]
    [MapperIgnoreSource(nameof(Auction.UpdatedAt))]
    [MapperIgnoreSource(nameof(Auction.Bids))]
    public static partial Response ToResponse(Auction auction);

    private static string MapStatus(AuctionStatus status) => status.Value;
    private static string MapCategory(AuctionCategory category) => category.Value;
    private static string MapCondition(ItemCondition condition) => condition.Value;
}
