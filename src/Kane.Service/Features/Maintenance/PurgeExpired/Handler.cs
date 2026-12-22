using Kane.Common.Enums;
using Kane.Database;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Maintenance.PurgeExpired;

/// <summary>
/// Expurgo em ordem de dependência, na mesma transação: leilões velhos, depois as sessões que já não são referenciadas por nada,
/// depois o extrato de bot que ficou sem leilão. Cada passo só apaga o que já cumpriu o seu papel.
/// </summary>
public sealed class Handler(KaneDbContext db, TimeProvider clock) : ICommandHandler<Command, Response>
{
    /// <summary>A chave só protege enquanto uma retentativa é plausível; depois disso é peso morto.</summary>
    public static readonly TimeSpan IdempotencyRetention = TimeSpan.FromDays(8);

    /// <summary>Só se apaga o que JÁ foi entregue; pendente e com falha ficam, são o rastro para investigar.</summary>
    public static readonly TimeSpan OutboxRetention = TimeSpan.FromDays(7);

    /// <summary>Recarga de bot é só rastro operacional; depois disto não explica mais nada.</summary>
    public static readonly TimeSpan BotRefillRetention = TimeSpan.FromDays(7);

    /// <summary>Quanto tempo um leilão encerrado continua visível (com os lances, em cascata) antes de sair.</summary>
    public static readonly TimeSpan ClosedAuctionRetention = TimeSpan.FromDays(1);

    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var idempotencyLimit = now - IdempotencyRetention;
        var outboxLimit = now - OutboxRetention;
        var auctionLimit = now - ClosedAuctionRetention;
        var refillLimit = now - BotRefillRetention;

        var keys = await db.IdempotencyRecords.Where(r => r.CreatedAt < idempotencyLimit).ExecuteDeleteAsync(ct);
        var messages = await db.OutboxMessages.Where(m => m.ProcessedAt != null && m.ProcessedAt < outboxLimit).ExecuteDeleteAsync(ct);

        // Os lances saem junto (cascata); o extrato só perde o vínculo com o leilão (SetNull) e continua explicando o saldo.
        var auctions = await db.Auctions.Where(a => a.Status == AuctionStatus.Closed && a.ClosedAt < auctionLimit).ExecuteDeleteAsync(ct);

        // Sessão vencida só sai quando nada mais aponta para ela (lance, leilão criado, liderança); o resto espera o leilão ser apagado.
        // Bot nunca é apagado. O extrato do participante vai junto (cascata).
        var participants = await db.Participants
            .Where(p => !p.IsBot && p.ExpiresAt < now
                && !db.Bids.Any(b => b.ParticipantId == p.Id)
                && !db.Auctions.Any(a => a.CreatorParticipantId == p.Id || a.LeaderParticipantId == p.Id))
            .ExecuteDeleteAsync(ct);

        // O bot vive para sempre e aposta o tempo todo: sem isto o extrato dele só cresce. Perde o vínculo e depois o lançamento.
        var botEntries = await db.CreditEntries
            .Where(c => c.Participant.IsBot
                && ((c.AuctionId == null && (c.Type == CreditEntryType.BidHold || c.Type == CreditEntryType.BidRelease))
                    || (c.Type == CreditEntryType.Refill && c.CreatedAt < refillLimit)))
            .ExecuteDeleteAsync(ct);

        return new Response(keys, messages, auctions, participants, botEntries);
    }
}
