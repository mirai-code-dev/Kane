namespace Kane.Service.Infrastructure;

/// <summary>Já resolvido pelo host (JWT no Api, contexto de sistema no Worker): a autenticação é do host, o núcleo só pergunta.</summary>
public interface IAuthenticationContext
{
    bool IsAuthenticated { get; }

    Guid? ParticipantId { get; }

    bool HasRole(string role);
}
