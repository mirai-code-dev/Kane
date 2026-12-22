using Kane.Common.Constantes;
using Kane.Service.Infrastructure;

namespace Kane.Infrastructure;

/// <summary>
/// Contexto de quem executa sem sessão de participante: o Worker (encerramento, bot, limpeza). Autenticado como cargo
/// <c>system</c>, sem participante. Vive aqui porque Api (nos testes) e Worker precisam dele.
/// </summary>
public sealed class SystemAuthenticationContext : IAuthenticationContext
{
    public bool IsAuthenticated => true;
    public Guid? ParticipantId => null;
    public bool HasRole(string role) => role == Roles.System;
}
