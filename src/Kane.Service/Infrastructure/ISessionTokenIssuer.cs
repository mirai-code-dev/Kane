namespace Kane.Service.Infrastructure;

/// <summary>
/// Emite o token que o participante usa nas próximas chamadas. O formato (JWT, assinatura, chave) é do host que o implementa;
/// o núcleo só diz de quem é o token e até quando vale.
/// </summary>
public interface ISessionTokenIssuer
{
    string Issue(Guid participantId, DateTimeOffset expiresAt);
}
