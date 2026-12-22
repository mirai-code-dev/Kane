using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Questions.List;

/// <summary>Teto fixo: as novas chegam ao vivo pelo SignalR.</summary>
[RequireRole(Roles.Participant)]
public sealed record Query(Guid AuctionId) : IQuery<IReadOnlyList<QuestionItem>>
{
    public const int Limit = 50;
}
