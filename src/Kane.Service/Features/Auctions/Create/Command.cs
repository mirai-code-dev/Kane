using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Auctions.Create;

public static class Defaults
{
    public const int AntiSnipingSeconds = 30;
    public const int MaxExtensions = 10;
}

/// <summary>A duração vira data de fim com o relógio do servidor, nunca o do cliente. Anti-sniping 0 e 0 desliga.</summary>
[RequireRole(Roles.Participant)]
public sealed record Command(
    string Title,
    string? Description,
    long StartingPrice,
    long MinIncrement,
    int DurationMinutes,
    int AntiSnipingWindowSeconds = Defaults.AntiSnipingSeconds,
    int AntiSnipingExtensionSeconds = Defaults.AntiSnipingSeconds,
    int MaxExtensions = Defaults.MaxExtensions,
    string? Category = null,
    string? Condition = null) : ICommand<Response>;
