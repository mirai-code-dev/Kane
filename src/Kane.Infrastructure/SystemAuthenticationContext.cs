using Kane.Common.Constantes;
using Kane.Service.Infrastructure;

namespace Kane.Infrastructure;

/// <summary>
/// Contexto do Worker (cargo <c>system</c>). <see cref="ActAs"/> coloca o bot no contexto também com o cargo <c>participant</c>, para ele usar
/// os mesmos casos de uso e regras de qualquer pessoa. Um escopo por ação: o contexto é scoped.
/// </summary>
public sealed class SystemAuthenticationContext : IAuthenticationContext
{
    public bool IsAuthenticated => true;
    public Guid? ParticipantId { get; private set; }

    public void ActAs(Guid participantId) => ParticipantId = participantId;

    public bool HasRole(string role) => role == Roles.System || (role == Roles.Participant && ParticipantId is not null);
}
