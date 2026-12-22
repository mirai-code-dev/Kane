using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Maintenance.PurgeExpired;

/// <summary>Sem o expurgo, as tabelas de infraestrutura só crescem.</summary>
[RequireRole(Roles.System)]
public sealed record Command : ICommand<Response>;
