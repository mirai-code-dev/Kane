using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Auctions.CloseExpired;

/// <summary>Em lote, para não segurar uma transação grande. O servidor é quem encerra; o cliente só mostra a contagem.</summary>
[RequireRole(Roles.System)]
public sealed record Command(int BatchSize = 100) : ICommand<Response>;
