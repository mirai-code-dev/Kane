using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Auctions.CloseExpired;

/// <summary>
/// Encerra os leilões abertos cujo fim já passou. Disparado pelo Worker a cada poucos segundos; o servidor é quem encerra,
/// o cliente só mostra a contagem. Em lote, para não segurar uma transação grande.
/// </summary>
[RequireRole(Roles.System)]
public sealed record Command(int BatchSize = 100) : ICommand<Response>;
