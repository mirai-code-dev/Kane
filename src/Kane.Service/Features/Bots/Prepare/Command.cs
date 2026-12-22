using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Bots.Prepare;

/// <summary>Só escreve quando falta bot ou saldo. Disparado pelo Worker a cada ciclo.</summary>
[RequireRole(Roles.System)]
public sealed record Command(int Count, long Credits, long RefillBelow) : ICommand<Response>;
