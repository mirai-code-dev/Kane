using Mediator;
using Microsoft.AspNetCore.Mvc;
using Answer = Kane.Service.Features.Questions.Answer;
using Ask = Kane.Service.Features.Questions.Ask;
using List = Kane.Service.Features.Questions.List;

namespace Kane.Api.Controllers;

[Route("api/auctions/{auctionId:guid}/questions")]
[ApiController]
[Tags("Perguntas")]
public class QuestionsController(ISender sender) : ControllerBase
{
    public sealed record AskRequest(string Text);

    public sealed record AnswerRequest(string Text);

    [HttpPost]
    [EndpointSummary("Perguntar ao vendedor")]
    [EndpointDescription(
        "Pergunta pública, que o criador do leilão responde. O criador não pergunta no próprio leilão, " +
        "e quem já tem 3 perguntas sem resposta espera.")]
    [ProducesResponseType<Ask.Response>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Perguntar(Guid auctionId, AskRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new Ask.Command(auctionId, request.Text), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    [HttpPost("{questionId:guid}/answer")]
    [EndpointSummary("Responder pergunta")]
    [EndpointDescription("Só o criador do leilão responde, uma vez por pergunta. A resposta chega a todos ao vivo.")]
    [ProducesResponseType<Answer.Response>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Responder(Guid auctionId, Guid questionId, AnswerRequest request, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new Answer.Command(auctionId, questionId, request.Text), cancellationToken);
        return Ok(response);
    }

    [HttpGet]
    [EndpointSummary("Recuperar perguntas do leilão")]
    [EndpointDescription("As 50 mais recentes, da última para a primeira.")]
    [ProducesResponseType<IReadOnlyList<List.QuestionItem>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RecuperarPerguntasDoLeilao(Guid auctionId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new List.Query(auctionId), cancellationToken);
        return Ok(response);
    }
}
