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
    [EndpointDescription(
        "Cria um participante anônimo, com nome gerado e saldo fictício, e devolve o token da sessão. " +
        "Não há e-mail nem senha, e a sessão expira em cerca de 24 horas.")]
    [ProducesResponseType<Start.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> IniciarSessao(CancellationToken cancellationToken)
    {
        var response = await sender.Send(new Start.Command(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }
}
