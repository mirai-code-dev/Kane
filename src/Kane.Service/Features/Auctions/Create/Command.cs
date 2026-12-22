using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Auctions.Create;

/// <summary>Abre um leilão. A duração vira data de fim com o relógio do servidor, nunca com o do cliente.</summary>
[RequirePermission(Permissions.AuctionsCreate)]
public sealed record Command(
    string Title,
    string? Description,
    long StartingPrice,
    long MinIncrement,
    int DurationMinutes) : ICommand<Response>;
