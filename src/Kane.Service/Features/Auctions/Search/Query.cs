using Kane.Common.Constantes;
using Kane.Common.Enums;
using Kane.Common.Pagination;
using Kane.Database.Entities;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Auctions.Search;

/// <summary>
/// Status aceita os valores de <c>AuctionStatus</c> e <c>Won</c>: encerrados em que quem pergunta foi o vencedor.
/// O participante vem da sessão, preenchido pelo handler, nunca de quem chama.
/// </summary>
[RequireRole(Roles.Participant)]
public sealed record Query(string? Text, string? Status, PaginationParameters Pagination)
    : IQuery<PagedResponse<AuctionSummary>>, IListagemQuery<Auction>
{
    public const string Won = "Won";

    public Guid? ParticipantId { get; init; }

    public IQueryable<Auction> Processar(IQueryable<Auction> source)
    {
        if (!string.IsNullOrWhiteSpace(Text))
        {
            var text = Text.Trim();
            source = source.Where(a => a.Title.Contains(text));
        }

        if (Status == Won)
            source = source.Where(a => a.Status == AuctionStatus.Closed && a.LeaderParticipantId == ParticipantId);
        else if (Status is not null && AuctionStatus.TryFromValue(Status, out var status))
            source = source.Where(a => a.Status == status);

        return source;
    }
}
