using Kane.Database;
using Kane.Service.Events;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Questions.Answer;

public sealed class Handler(KaneDbContext db, TimeProvider clock, IAuthenticationContext auth) : ICommandHandler<Command, Response>
{
    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var participantId = auth.ParticipantId ?? throw new InternalException("Resposta sem participante na sessão.");

        var question = await db.Questions.Include(q => q.Auction)
            .SingleOrDefaultAsync(q => q.Id == command.QuestionId && q.AuctionId == command.AuctionId, ct)
            ?? throw new NotFoundException("Pergunta não encontrada.");
        // "Só o criador" é regra sobre o dado, não sobre o papel: mora aqui, não no atributo.
        if (question.Auction.CreatorParticipantId != participantId)
            throw new ForbiddenException("Só o criador do leilão responde.");
        if (question.Answer is not null)
            throw new ConflictException("Esta pergunta já foi respondida.");

        var now = clock.GetUtcNow();
        question.Answer = command.Text.Trim();
        question.AnsweredAt = now;
        db.Publish(new QuestionAnsweredEvent(question.AuctionId, question.Id, question.Answer, now));

        return new Response(question.Id, question.AuctionId, question.Answer, now);
    }
}
