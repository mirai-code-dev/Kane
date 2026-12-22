using System.Security.Claims;
using Kane.Api.Authentication;
using Kane.Service.Infrastructure;

namespace Kane.Api.Adapters;

/// <summary>Porta que só existe por causa do modelo de hospedagem: lê o usuário do HttpContext. O Worker terá a sua (contexto de sistema).</summary>
public sealed class HttpAuthenticationContext(IHttpContextAccessor accessor) : IAuthenticationContext
{
    private ClaimsPrincipal? User => accessor.HttpContext?.User;

    public bool IsAuthenticated => User?.Identity?.IsAuthenticated == true;

    public Guid? ParticipantId => Guid.TryParse(User?.FindFirstValue(AuthClaims.Subject), out var id) ? id : null;

    public bool HasPermission(string permission) => User?.HasClaim(AuthClaims.Permission, permission) == true;
}
