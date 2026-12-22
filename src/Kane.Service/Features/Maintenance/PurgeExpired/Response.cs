namespace Kane.Service.Features.Maintenance.PurgeExpired;

public sealed record Response(
    int IdempotencyKeysRemoved,
    int OutboxMessagesRemoved,
    int AuctionsRemoved,
    int ParticipantsRemoved,
    int BotLedgerEntriesRemoved);
