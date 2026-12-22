using Kane.Common.Enums;

namespace Kane.Database.Entities;

public class Auction : Entity, IAuditColumns
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public long StartingPrice { get; set; }
    /// <summary>Quanto o próximo lance precisa superar o atual.</summary>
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

    /// <summary>Lance líder (nulo enquanto não há lances).</summary>
    public long? CurrentBidAmount { get; set; }
    public Guid? LeaderParticipantId { get; set; }
    public Participant? LeaderParticipant { get; set; }

    public DateTimeOffset? ClosedAt { get; set; }
    /// <summary>Concorrência otimista: dois lances no mesmo instante, só um grava.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public List<Bid> Bids { get; set; } = [];

    /// <summary>Menor valor aceito para o próximo lance.</summary>
    public long NextMinimumBid() => CurrentBidAmount is { } atual ? atual + MinIncrement : StartingPrice;
}
