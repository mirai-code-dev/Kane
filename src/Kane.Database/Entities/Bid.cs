namespace Kane.Database.Entities;

public class Bid : Entity
{
    public Guid AuctionId { get; set; }
    public Auction Auction { get; set; } = null!;
    public Guid ParticipantId { get; set; }
    public Participant Participant { get; set; } = null!;
    public long Amount { get; set; }
    public DateTimeOffset PlacedAt { get; set; }
    /// <summary>Subida feita pelo sistema em nome de quem tem teto de lance automático.</summary>
    public bool IsAuto { get; set; }
}
