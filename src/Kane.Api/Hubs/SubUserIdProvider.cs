using Kane.Api.Authentication;
using Microsoft.AspNetCore.SignalR;

namespace Kane.Api.Hubs;

/// <summary>Usa o claim <c>sub</c>, porque os claims de entrada não são mapeados.</summary>
public sealed class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.FindFirst(AuthClaims.Subject)?.Value;
}
