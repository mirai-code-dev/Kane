using Kane.Common.Constantes;
using Kane.Common.Idempotency;
using Kane.Service.Mediator.Authorization;
using Kane.Service.Mediator.Idempotency;
using Mediator;

namespace Kane.Service.Features.Bids.Place;

/// <summary>
/// Dá um lance. Quem dá é o participante da sessão; o relógio é sempre o do servidor. A chave é derivada pela borda de
/// (participante, leilão, valor): repetir o mesmo lance devolve a resposta do primeiro, mesmo que outro lance já o tenha coberto.
/// </summary>
[RequireRole(Roles.Participant)]
public sealed record Command(Guid AuctionId, long Amount, Guid IdempotencyKey) : ICommand<Response>, IIdempotentRequest
{
    /// <summary>A única forma de montar o comando: a chave nasce dos dados (mesma pessoa, leilão e valor = mesma operação), igual para a API e para o bot.</summary>
    public static Command For(Guid participantId, Guid auctionId, long amount) =>
        new(auctionId, amount, IdempotencyKeys.Derive("PlaceBid", participantId, auctionId, amount));
}
