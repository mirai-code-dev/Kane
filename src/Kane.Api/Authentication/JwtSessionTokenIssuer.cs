using Kane.Common.Constantes;
using Kane.Service.Infrastructure;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Kane.Api.Authentication;

/// <summary>Emite o JWT da sessão anônima: id do participante, permissões e validade igual à da sessão. Sem refresh: expirou, começa outra.</summary>
public sealed class JwtSessionTokenIssuer(JwtSettings settings, SymmetricSecurityKey key) : ISessionTokenIssuer
{
    private readonly JsonWebTokenHandler _handler = new();
    private readonly SigningCredentials _credentials = new(key, SecurityAlgorithms.HmacSha256);

    public string Issue(Guid participantId, DateTimeOffset expiresAt)
    {
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = _credentials,
            Claims = new Dictionary<string, object>
            {
                [AuthClaims.Subject] = participantId.ToString(),
                [AuthClaims.Permission] = Permissions.Participant,
            },
        };
        return _handler.CreateToken(descriptor);
    }
}
