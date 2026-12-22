using Kane.Common.Constantes;
using Kane.Service.Mediator.Authorization;
using Mediator;

namespace Kane.Service.Features.Maintenance.PurgeExpired;

/// <summary>Expurgo das tabelas de infraestrutura (chaves de idempotência e outbox já entregue). Sem ele, elas só crescem. Disparado pelo Worker.</summary>
[RequireRole(Roles.System)]
public sealed record Command : ICommand<Response>;
