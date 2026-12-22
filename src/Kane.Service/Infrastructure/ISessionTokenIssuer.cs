namespace Kane.Service.Infrastructure;

/// <summary>O formato (JWT, assinatura, chave) é do host; o núcleo só diz de quem é o token e até quando vale.</summary>
public interface ISessionTokenIssuer
{
    string Issue(Guid participantId, DateTimeOffset expiresAt);
}
