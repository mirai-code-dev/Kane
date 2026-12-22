using Kane.Database;
using Kane.Service.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Auctions.Get;

public sealed class Handler(KaneDbContext db) : IQueryHandler<Query, Response>
{
    public async ValueTask<Response> Handle(Query query, CancellationToken ct)
    {
        var auction = await db.Auctions.AsNoTracking()
            .Include(a => a.CreatorParticipant).Include(a => a.LeaderParticipant)
            .SingleOrDefaultAsync(a => a.Id == query.Id, ct)
            ?? throw new NotFoundException("Leilão não encontrado.");
        var bidCount = await db.Bids.CountAsync(b => b.AuctionId == query.Id, ct);

        return Mapper.ToResponse(auction, auction.CreatorParticipant!.DisplayName, auction.LeaderParticipant?.DisplayName, bidCount);
    }
}
