namespace Kane.Database.Entities;

public class Bid
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid AuctionId { get; set; }
    public Auction Auction { get; set; } = null!;
    public Guid ParticipantId { get; set; }
    public Participant Participant { get; set; } = null!;
    public long Amount { get; set; }
    public DateTimeOffset PlacedAt { get; set; }
}
