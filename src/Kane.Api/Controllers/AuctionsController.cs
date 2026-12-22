using Kane.Common.Pagination;
using Mediator;
using Microsoft.AspNetCore.Mvc;
using Create = Kane.Service.Features.Auctions.Create;
using Get = Kane.Service.Features.Auctions.Get;
using Search = Kane.Service.Features.Auctions.Search;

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

    [HttpGet]
    [EndpointSummary("Buscar leilões")]
    [EndpointDescription("Lista paginada, do mais novo para o mais antigo. pageSize vai até 50.")]
    [ProducesResponseType<PagedResponse<Search.AuctionSummary>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> BuscarLeiloes(
        [FromQuery] string? text, [FromQuery] string? status, [FromQuery] int page = 1, [FromQuery] int pageSize = PaginationParameters.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var response = await sender.Send(new Search.Query(text, status, new PaginationParameters(page, pageSize)), cancellationToken);
        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    [EndpointSummary("Recuperar leilão")]
    [ProducesResponseType<Get.Response>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecuperarLeilao(Guid id, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new Get.Query(id), cancellationToken);
        return Ok(response);
    }
}
