using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Infrastructure;
using Kane.Service.Services.Participants;
using Kane.Service.Services.Sessions;
using Mediator;

namespace Kane.Service.Features.Sessions.Start;

public sealed class Handler(
    KaneDbContext db,
    TimeProvider clock,
    SessionSettings settings,
    IDisplayNameGenerator names,
    ISessionTokenIssuer tokens) : ICommandHandler<Command, Response>
{
    public ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var participant = new Participant
        {
            DisplayName = names.Next(),
            AvailableCredits = settings.InitialCredits,
            ExpiresAt = clock.GetUtcNow() + settings.Lifetime,
        };

        // O saldo do participante sempre se explica pelo extrato: o primeiro movimento é o saldo inicial.
        participant.CreditEntries.Add(new CreditEntry { Type = CreditEntryType.InitialGrant, Amount = settings.InitialCredits });
        db.Participants.Add(participant);

        // Quem grava é o TransactionBehavior. Se o commit falhar, o token emitido aqui aponta para um participante que não existe.
        var token = tokens.Issue(participant.Id, participant.ExpiresAt);

        return ValueTask.FromResult(new Response(participant.Id, participant.DisplayName, participant.AvailableCredits, participant.ExpiresAt, token));
    }
}
