using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Start = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Controllers;

[Route("api/sessions")]
[ApiController]
[Tags("Sessões")]
public class SessionsController(ISender sender) : ControllerBase
{
    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimiting.SessionsPolicy)]
    [EndpointSummary("Iniciar sessão")]
    [EndpointDescription("Cria uma sessão anônima de demonstração, com saldo fictício, e devolve o token.")]
    [ProducesResponseType<Start.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> IniciarSessao(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new Start.Command(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
