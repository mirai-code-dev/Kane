using Mediator;
using Microsoft.AspNetCore.Mvc;
using Create = Kane.Service.Features.Auctions.Create;

namespace Kane.Api.Controllers;

[Route("api/auctions")]
[ApiController]
[Tags("Leilões")]
public class AuctionsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [EndpointSummary("Criar leilão")]
    [EndpointDescription("Abre um leilão. A duração é contada pelo relógio do servidor.")]
    [ProducesResponseType<Create.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> CriarLeilao(Create.Command command, CancellationToken cancellationToken)
    {
        var response = await sender.Send(command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
