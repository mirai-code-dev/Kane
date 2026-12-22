using Kane.Api.Authentication;
using Microsoft.AspNetCore.SignalR;

namespace Kane.Api.Hubs;

/// <summary>Identifica o usuário do SignalR pelo participante da sessão (claim <c>sub</c>, já que não mapeamos os claims de entrada).</summary>
public sealed class SubUserIdProvider : IUserIdProvider
{
    public string? GetUserId(HubConnectionContext connection) => connection.User.FindFirst(AuthClaims.Subject)?.Value;
}
