using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using List = Kane.Service.Features.Bids.List;
using Place = Kane.Service.Features.Bids.Place;

namespace Kane.Api.Controllers;

[Route("api/auctions/{auctionId:guid}/bids")]
[ApiController]
[Tags("Lances")]
public class BidsController(ISender sender, IAuthenticationContext auth) : ControllerBase
{
    public sealed record PlaceBidRequest(long Amount, long? MaxAmount = null);

    [HttpPost]
    [EndpointSummary("Dar lance")]
    [EndpointDescription(
        "Reserva do saldo o valor do lance enquanto o participante lidera. " +
        "Com maxAmount o lance é automático: o sistema cobre os rivais, só o necessário, até esse teto, " +
        "e é o teto que fica reservado (a sobra volta no encerramento). " +
        "Repetir o mesmo lance devolve a resposta do primeiro.")]
    [ProducesResponseType<Place.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DarLance(Guid auctionId, PlaceBidRequest request, CancellationToken cancellationToken)
    {
        var command = Place.Command.For(auth.ParticipantId ?? Guid.Empty, auctionId, request.Amount, request.MaxAmount);
        var response = await sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpGet]
    [EndpointSummary("Recuperar lances do leilão")]
    [EndpointDescription(
        "Os 50 lances mais recentes, do último para o primeiro, " +
        "incluindo os que o lance automático deu em nome de alguém.")]
    [ProducesResponseType<IReadOnlyList<List.BidItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecuperarLancesDoLeilao(Guid auctionId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new List.Query(auctionId), cancellationToken);
        return Ok(response);
    }
}
