using Kane.Database;
using Kane.Service.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Bids.List;

public sealed class Handler(KaneDbContext db) : IQueryHandler<Query, IReadOnlyList<BidItem>>
{
    public async ValueTask<IReadOnlyList<BidItem>> Handle(Query query, CancellationToken ct)
    {
        if (!await db.Auctions.AnyAsync(a => a.Id == query.AuctionId, ct))
            throw new NotFoundException("Leilão não encontrado.");

        return await db.Bids.AsNoTracking()
            .Where(b => b.AuctionId == query.AuctionId)
            .OrderByDescending(b => b.Amount).ThenByDescending(b => b.Id) // o valor só cresce; no empate de teto o automático do líder vem depois
            .Take(Query.Limit)
            .Select(b => new BidItem(b.Id, b.Amount, b.ParticipantId, b.Participant.DisplayName, b.PlacedAt, b.IsAuto))
            .ToListAsync(ct);
    }
}
