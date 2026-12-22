using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Events;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Questions.Ask;

public sealed class Handler(KaneDbContext db, TimeProvider clock, IAuthenticationContext auth) : ICommandHandler<Command, Response>
{
    /// <summary>Sem teto, uma sessão encheria a tela do vendedor; quem já tem perguntas sem resposta espera.</summary>
    public const int MaxUnanswered = 3;

    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var participantId = auth.ParticipantId ?? throw new InternalException("Pergunta sem participante na sessão.");
        var now = clock.GetUtcNow();

        var auction = await db.Auctions.AsNoTracking().SingleOrDefaultAsync(a => a.Id == command.AuctionId, ct)
            ?? throw new NotFoundException("Leilão não encontrado.");
        if (auction.Status != AuctionStatus.Open || now >= auction.EndsAt)
            throw new ConflictException("Leilão encerrado.");
        if (auction.CreatorParticipantId == participantId)
            throw new ForbiddenException("O criador não pergunta no próprio leilão.");

        var unanswered = await db.Questions.CountAsync(
            q => q.AuctionId == auction.Id && q.AskerParticipantId == participantId && q.Answer == null, ct);
        if (unanswered >= MaxUnanswered)
            throw new ConflictException("Aguarde o vendedor responder às suas perguntas.");

        var asker = await db.Participants.AsNoTracking().SingleOrDefaultAsync(p => p.Id == participantId, ct)
            ?? throw new UnauthorizedException("Sessão ausente ou expirada.");

        var question = new Question
        {
            AuctionId = auction.Id,
            AskerParticipantId = participantId,
            Text = command.Text.Trim(),
            CreatedAt = now,
        };
        db.Questions.Add(question);
        db.Publish(new QuestionAskedEvent(auction.Id, question.Id, participantId, asker.DisplayName, question.Text, now));

        return new Response(question.Id, auction.Id, question.Text, now);
    }
}
