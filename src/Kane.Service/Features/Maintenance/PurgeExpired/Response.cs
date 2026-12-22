namespace Kane.Service.Features.Maintenance.PurgeExpired;

public sealed record Response(int IdempotencyKeysRemoved, int OutboxMessagesRemoved);
