using Kane.Common.Idempotency;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Place = Kane.Service.Features.Bids.Place;

namespace Kane.Api.Controllers;

[Route("api/auctions/{auctionId:guid}/bids")]
[ApiController]
[Tags("Lances")]
public class BidsController(ISender sender, IAuthenticationContext auth) : ControllerBase
{
    public sealed record PlaceBidRequest(long Amount);

    [HttpPost]
    [EndpointSummary("Dar lance")]
    [EndpointDescription("Reserva o valor do saldo do participante. Repetir o mesmo lance (retentativa) devolve a resposta do primeiro. 409 se o lance não supera o atual, o leilão encerrou ou outro lance chegou antes.")]
    [ProducesResponseType<Place.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DarLance(Guid auctionId, PlaceBidRequest request, CancellationToken cancellationToken)
    {
        // A borda deriva a chave dos dados: a mesma pessoa, no mesmo leilão, com o mesmo valor, é a mesma operação.
        var key = IdempotencyKeys.Derive("PlaceBid", auth.ParticipantId ?? Guid.Empty, auctionId, request.Amount);
        var response = await sender.Send(new Place.Command(auctionId, request.Amount, key), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
