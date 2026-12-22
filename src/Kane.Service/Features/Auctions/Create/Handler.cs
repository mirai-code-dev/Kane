using Kane.Database;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Mediator;

namespace Kane.Service.Features.Auctions.Create;

public sealed class Handler(KaneDbContext db, TimeProvider clock, IAuthenticationContext auth) : ICommandHandler<Command, Response>
{
    public ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        // O criador vem da sessão, nunca do corpo da requisição.
        var creatorId = auth.ParticipantId ?? throw new InternalException("Leilão criado sem participante na sessão.");

        var auction = Mapper.ToEntity(command, creatorId, clock.GetUtcNow());
        db.Auctions.Add(auction);

        // Quem grava é o TransactionBehavior.
        return ValueTask.FromResult(Mapper.ToResponse(auction));
    }
}
