using Kane.Common.Pagination;
using Kane.Database;
using Kane.Database.Extensions;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Auctions.Search;

public sealed class Handler(KaneDbContext db, IAuthenticationContext auth) : IQueryHandler<Query, PagedResponse<AuctionSummary>>
{
    public async ValueTask<PagedResponse<AuctionSummary>> Handle(Query query, CancellationToken ct)
    {
        var page = await db.Auctions.AsNoTracking().ToPagedAsync(query with { ParticipantId = auth.ParticipantId }, ct);
        return page.Map(Mapper.ToSummary);
    }
}
