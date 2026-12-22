namespace Kane.Service.Events;

/// <param name="LeaderParticipantId">Dono do lance: no lance automático é quem foi coberto pelo sistema, não quem acabou de
/// chegar.</param>
/// <param name="EndsAt">Fim do leilão depois do lance: o anti-sniping pode ter empurrado.</param>
public sealed record BidPlacedEvent(
    Guid AuctionId,
    Guid BidId,
    long Amount,
    Guid LeaderParticipantId,
    string LeaderDisplayName,
    DateTimeOffset PlacedAt,
    DateTimeOffset EndsAt,
    bool IsAuto);

/// <param name="ReleasedAmount">O que voltou ao saldo: o teto que estava reservado.</param>
public sealed record OutbidEvent(Guid ParticipantId, Guid AuctionId, long YourAmount, long NewAmount, long ReleasedAmount);

/// <param name="ReleasedAmount">Sobra do teto do vencedor que voltou ao saldo dele (teto menos o preço final).</param>
public sealed record AuctionClosedEvent(
    Guid AuctionId,
    Guid? WinnerParticipantId,
    long? WinningAmount,
    DateTimeOffset ClosedAt,
    long ReleasedAmount);

public sealed record QuestionAskedEvent(
    Guid AuctionId,
    Guid QuestionId,
    Guid AskerParticipantId,
    string AskerDisplayName,
    string Text,
    DateTimeOffset CreatedAt);

public sealed record QuestionAnsweredEvent(Guid AuctionId, Guid QuestionId, string Answer, DateTimeOffset AnsweredAt);
