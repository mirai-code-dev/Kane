namespace Kane.Service.Infrastructure;

/// <summary>
/// Quem está executando o caso de uso, já resolvido pelo host (JWT no Api, contexto de sistema no Worker).
/// A autenticação é do host; o núcleo só pergunta.
/// </summary>
public interface IAuthenticationContext
{
    bool IsAuthenticated { get; }

    /// <summary>Id do participante da sessão anônima; nulo quando não autenticado.</summary>
    Guid? ParticipantId { get; }

    bool HasPermission(string permission);
}
