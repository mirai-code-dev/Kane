namespace Kane.Service.Features.Bids.Place;

/// <param name="Amount">O valor que o participante deu.</param>
/// <param name="EndsAt">Fim do leilão depois do lance: o anti-sniping pode ter empurrado.</param>
/// <param name="CurrentAmount">O valor do leilão agora: com lance automático rival, pode ser maior que <c>Amount</c>.</param>
/// <param name="IsLeader">Falso quando o teto de outro participante cobriu este lance na hora.</param>
public sealed record Response(
    Guid BidId,
    Guid AuctionId,
    long Amount,
    DateTimeOffset PlacedAt,
    DateTimeOffset EndsAt,
    long AvailableCredits,
    long CurrentAmount,
    bool IsLeader);
