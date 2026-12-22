using Kane.Common.Enums;

namespace Kane.Database.Entities;

public class Auction : IAuditColumns
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public required string Title { get; set; }
    public string? Description { get; set; }
    public long StartingPrice { get; set; }
    /// <summary>Quanto o próximo lance precisa superar o atual.</summary>
    public long MinIncrement { get; set; }
    /// <summary>Fim previsto; o relógio é sempre o do servidor e o anti-sniping empurra esta data.</summary>
    public DateTimeOffset EndsAt { get; set; }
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
