using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Bots.PendingQuestions;

/// <summary>Perguntas sem resposta nos leilões que um bot abriu. A espera dá tempo de a pergunta aparecer na tela antes da
/// resposta.</summary>
[RequireRole(Roles.System)]
public sealed record Query(int MinAgeSeconds = 3, int Limit = 10) : IQuery<IReadOnlyList<PendingQuestion>>;

public sealed record PendingQuestion(Guid QuestionId, Guid AuctionId, Guid CreatorParticipantId);
