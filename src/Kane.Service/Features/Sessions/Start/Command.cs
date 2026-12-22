using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Sessions.Start;

/// <summary>Um clique cria o participante anônimo. Público de propósito: ainda não existe sessão para autenticar.</summary>
[AnonymousAccess]
public sealed record Command : ICommand<Response>;
