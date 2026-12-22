using Kane.Database;
using Kane.Service.Exceptions;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Questions.List;

public sealed class Handler(KaneDbContext db) : IQueryHandler<Query, IReadOnlyList<QuestionItem>>
{
    public async ValueTask<IReadOnlyList<QuestionItem>> Handle(Query query, CancellationToken ct)
    {
        if (!await db.Auctions.AnyAsync(a => a.Id == query.AuctionId, ct))
            throw new NotFoundException("Leilão não encontrado.");

        return await db.Questions.AsNoTracking()
            .Where(q => q.AuctionId == query.AuctionId)
            .OrderByDescending(q => q.CreatedAt).ThenByDescending(q => q.Id)
            .Take(Query.Limit)
            .Select(q => new QuestionItem(q.Id, q.AskerParticipantId, q.Asker.DisplayName, q.Text, q.Answer, q.CreatedAt, q.AnsweredAt))
            .ToListAsync(ct);
    }
}
