using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Bots.Prepare;

/// <summary>Garante que existem <paramref name="Count"/> bots e que nenhum está sem saldo. Disparado pelo Worker a cada ciclo; só escreve quando falta algo.</summary>
[RequireRole(Roles.System)]
public sealed record Command(int Count, long Credits, long RefillBelow) : ICommand<Response>;
