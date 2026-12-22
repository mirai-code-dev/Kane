using Kane.Database;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Bots.PendingQuestions;

public sealed class Handler(KaneDbContext db, TimeProvider clock) : IQueryHandler<Query, IReadOnlyList<PendingQuestion>>
{
    public async ValueTask<IReadOnlyList<PendingQuestion>> Handle(Query query, CancellationToken ct)
    {
        var limit = clock.GetUtcNow().AddSeconds(-query.MinAgeSeconds);
        return await db.Questions.AsNoTracking()
            .Where(q => q.Answer == null && q.CreatedAt <= limit && q.Auction.CreatorParticipant!.IsBot)
            .OrderBy(q => q.CreatedAt)
            .Take(query.Limit)
            .Select(q => new PendingQuestion(q.Id, q.AuctionId, q.Auction.CreatorParticipantId))
            .ToListAsync(ct);
    }
}
