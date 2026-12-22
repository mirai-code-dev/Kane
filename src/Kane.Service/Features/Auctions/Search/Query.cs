using Kane.Common.Constantes;
using Kane.Common.Enums;
using Kane.Common.Pagination;
using Kane.Database.Entities;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Auctions.Search;

[RequireRole(Roles.Participant)]
public sealed record Query(string? Text, string? Status, PaginationParameters Pagination)
    : IQuery<PagedResponse<AuctionSummary>>, IListagemQuery<Auction>
{
    public IQueryable<Auction> Processar(IQueryable<Auction> source)
    {
        if (!string.IsNullOrWhiteSpace(Text))
        {
            var text = Text.Trim();
            source = source.Where(a => a.Title.Contains(text));
        }

        if (Status is not null && AuctionStatus.TryFromValue(Status, out var status))
            source = source.Where(a => a.Status == status);

        return source;
    }
}
