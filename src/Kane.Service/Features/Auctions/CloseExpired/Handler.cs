using Kane.Common.Enums;
using Kane.Database;
using Kane.Service.Events;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Auctions.CloseExpired;

/// <summary>
/// O valor do líder já saiu do saldo quando ele deu o lance, então encerrar só muda o estado: a reserva vira gasto.
/// Idempotente: um leilão já fechado não aparece na consulta. Se um lance mudou o leilão no meio (RowVersion), só aquele
/// leilão fica para o próximo ciclo.
/// </summary>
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

            db.Publish(new AuctionClosedEvent(auction.Id, auction.LeaderParticipantId, auction.CurrentBidAmount, now));
            closed++;
        }

        return new Response(closed);
    }
}
