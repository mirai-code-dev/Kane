using Kane.Common.Pagination;
using Kane.Database;
using Kane.Database.Extensions;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Auctions.Search;

public sealed class Handler(KaneDbContext db) : IQueryHandler<Query, PagedResponse<AuctionSummary>>
{
    public async ValueTask<PagedResponse<AuctionSummary>> Handle(Query query, CancellationToken ct)
    {
        var page = await db.Auctions.AsNoTracking().ToPagedAsync(query, ct);
        return page.Map(Mapper.ToSummary);
    }
}
