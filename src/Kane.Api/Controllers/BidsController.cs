using Mediator;
using Microsoft.AspNetCore.Mvc;
using Place = Kane.Service.Features.Bids.Place;

namespace Kane.Api.Controllers;

[Route("api/auctions/{auctionId:guid}/bids")]
[ApiController]
[Tags("Lances")]
public class BidsController(ISender sender) : ControllerBase
{
    public sealed record PlaceBidRequest(long Amount);

    [HttpPost]
    [EndpointSummary("Dar lance")]
    [EndpointDescription("Reserva o valor do saldo do participante. 409 se o lance não supera o atual, o leilão encerrou ou outro lance chegou antes.")]
    [ProducesResponseType<Place.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DarLance(Guid auctionId, PlaceBidRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new Place.Command(auctionId, request.Amount), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
