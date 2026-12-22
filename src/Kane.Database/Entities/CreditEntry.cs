using Kane.Common.Enums;

namespace Kane.Database.Entities;

/// <summary>Extrato append-only: o saldo do participante sempre se explica pela soma destes movimentos.</summary>
public class CreditEntry : ICreatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ParticipantId { get; set; }
    public Participant Participant { get; set; } = null!;
    public Guid? AuctionId { get; set; }
    public Auction? Auction { get; set; }
    public required CreditEntryType Type { get; set; }
    /// <summary>Com sinal: reserva é negativa, devolução e saldo inicial são positivos.</summary>
    public long Amount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
