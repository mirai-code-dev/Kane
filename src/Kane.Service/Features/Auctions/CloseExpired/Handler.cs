using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Events;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Auctions.CloseExpired;

/// <summary>O valor do líder já saiu do saldo no lance: encerrar só muda o estado. Idempotente: leilão fechado não aparece na
/// consulta.</summary>
public sealed class Handler(KaneDbContext db, TimeProvider clock) : ICommandHandler<Command, Response>
{
    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var now = clock.GetUtcNow();

        var due = await db.Auctions.AsNoTracking()
            .Where(a => a.Status == AuctionStatus.Open && a.EndsAt <= now)
            .OrderBy(a => a.EndsAt)
            .Take(command.BatchSize)
            .ToListAsync(ct);

        var closed = 0;
        foreach (var auction in due)
        {
            // Um UPDATE condicional por leilão, preso à versão que acabamos de ler. Se um lance mexeu nele no meio, só este
            // leilão fica para o próximo ciclo; os outros fecham. (Com SaveChanges, um conflito derrubaria o lote inteiro.)
            // ExecuteUpdate não passa pelo interceptor, então a data de alteração é preenchida aqui.
            var rows = await db.Auctions
                .Where(a => a.Id == auction.Id && a.RowVersion == auction.RowVersion)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(a => a.Status, AuctionStatus.Closed)
                    .SetProperty(a => a.ClosedAt, now)
                    .SetProperty(a => a.UpdatedAt, now), ct);
            if (rows == 0)
                continue;

            var released = await ReleaseExcessAsync(auction, ct);
            db.Publish(new AuctionClosedEvent(auction.Id, auction.LeaderParticipantId, auction.CurrentBidAmount, now, released));
            closed++;
        }

        return new Response(closed);
    }

    /// <summary>O líder reservou o teto; no fim paga só o preço final e a sobra volta ao saldo (atômico, como o resto do
    /// encerramento).</summary>
    private async Task<long> ReleaseExcessAsync(Auction auction, CancellationToken ct)
    {
        if (auction.LeaderParticipantId is not { } leaderId
            || auction.LeaderMaxBid is not { } ceiling
            || auction.CurrentBidAmount is not { } price
            || ceiling <= price)
            return 0;

        var excess = ceiling - price;
        await db.Participants.Where(p => p.Id == leaderId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.AvailableCredits, p => p.AvailableCredits + excess), ct);
        db.CreditEntries.Add(
            new CreditEntry { ParticipantId = leaderId, Type = CreditEntryType.BidRelease, Amount = excess, AuctionId = auction.Id });
        return excess;
    }
}
