using Kane.Common.Enums;
using Kane.Database;
using Kane.Service.Events;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Auctions.CloseExpired;

/// <summary>
/// O valor do líder já saiu do saldo quando ele deu o lance, então encerrar só muda o estado: a reserva vira gasto.
/// Idempotente: um leilão já fechado não aparece na consulta. Se um lance mudou o leilão no meio (RowVersion), a transação
/// vira 409 e o Worker tenta de novo no próximo ciclo.
/// </summary>
public sealed class Handler(KaneDbContext db, TimeProvider clock) : ICommandHandler<Command, Response>
{
    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var now = clock.GetUtcNow();

        var due = await db.Auctions
            .Where(a => a.Status == AuctionStatus.Open && a.EndsAt <= now)
            .OrderBy(a => a.EndsAt)
            .Take(command.BatchSize)
            .ToListAsync(ct);

        foreach (var auction in due)
        {
            auction.Status = AuctionStatus.Closed;
            auction.ClosedAt = now;
            db.Publish(new AuctionClosedEvent(auction.Id, auction.LeaderParticipantId, auction.CurrentBidAmount, now));
        }

        return new Response(due.Count);
    }
}
