using Kane.Common.Enums;

namespace Kane.Database.Entities;

public class Auction : Entity, IAuditColumns
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public AuctionCategory Category { get; set; } = AuctionCategory.Other;
    public ItemCondition Condition { get; set; } = ItemCondition.Good;
    public long StartingPrice { get; set; }
    public long MinIncrement { get; set; }
    /// <summary>Fim previsto; o relógio é sempre o do servidor e o anti-sniping empurra esta data.</summary>
    public DateTimeOffset EndsAt { get; set; }
    /// <summary>Quem abriu o leilão; só ele configura as regras dele.</summary>
    public Guid CreatorParticipantId { get; set; }
    public Participant? CreatorParticipant { get; set; }

    /// <summary>Anti-sniping: lance nos últimos N segundos empurra o fim em M segundos. Zero nos dois desliga.</summary>
    public int AntiSnipingWindowSeconds { get; set; }
    public int AntiSnipingExtensionSeconds { get; set; }
    /// <summary>Teto de prorrogações: sem ele, lances contínuos (os bots, por exemplo) manteriam o leilão aberto para sempre.</summary>
    public int MaxExtensions { get; set; }
    public int ExtensionsUsed { get; set; }

    public int ExtensionsLeft => Math.Max(0, MaxExtensions - ExtensionsUsed);

    public AuctionStatus Status { get; set; } = AuctionStatus.Open;

    public long? CurrentBidAmount { get; set; }
    /// <summary>Teto do lance automático do líder; é o que fica reservado do saldo dele (sem lance automático, igual ao lance
    /// atual).</summary>
    public long? LeaderMaxBid { get; set; }
    public Guid? LeaderParticipantId { get; set; }
    public Participant? LeaderParticipant { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }
    /// <summary>Concorrência otimista: dois lances no mesmo instante, só um grava.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public List<Bid> Bids { get; set; } = [];

    public long NextMinimumBid() => CurrentBidAmount is { } atual ? atual + MinIncrement : StartingPrice;
}
