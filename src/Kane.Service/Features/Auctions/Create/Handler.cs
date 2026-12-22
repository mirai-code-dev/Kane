using Kane.Database;
using Mediator;

namespace Kane.Service.Features.Auctions.Create;

public sealed class Handler(KaneDbContext db, TimeProvider clock) : ICommandHandler<Command, Response>
{
    public ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var auction = Mapper.ToEntity(command, clock.GetUtcNow());
        db.Auctions.Add(auction);

        // Quem grava é o TransactionBehavior.
        return ValueTask.FromResult(Mapper.ToResponse(auction));
    }
}
