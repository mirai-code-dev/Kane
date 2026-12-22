using Kane.Common.Constantes;
using Kane.Service.Infrastructure;

namespace Kane.Infrastructure;

/// <summary>
/// Contexto de quem executa sem sessão HTTP: o Worker. Autenticado como cargo <c>system</c>. O bot é um participante de verdade:
/// <see cref="ActAs"/> o coloca no contexto e ele passa a ter também o cargo <c>participant</c>, então dá lance e cria leilão
/// pelos mesmos casos de uso (e pelas mesmas regras) de qualquer pessoa. Um escopo por ação: o contexto é scoped.
/// </summary>
public sealed class SystemAuthenticationContext : IAuthenticationContext
{
    public bool IsAuthenticated => true;
    public Guid? ParticipantId { get; private set; }

    public void ActAs(Guid participantId) => ParticipantId = participantId;

    public bool HasRole(string role) => role == Roles.System || (role == Roles.Participant && ParticipantId is not null);
}
