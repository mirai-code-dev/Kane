using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Events;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Bids.Place;

/// <summary>
/// A regra do leilão. Tudo na mesma transação (quem grava é o TransactionBehavior): o lance, a reserva do novo líder,
/// a devolução ao líder anterior e o anti-sniping. Corrida entre dois lances: o <c>RowVersion</c> do leilão (e dos
/// participantes) deixa só um gravar; o outro vira 409 e tenta de novo.
/// </summary>
public sealed class Handler(KaneDbContext db, TimeProvider clock, IAuthenticationContext auth) : ICommandHandler<Command, Response>
{
    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var participantId = auth.ParticipantId ?? throw new InternalException("Lance sem participante na sessão.");
        var now = clock.GetUtcNow();

        var auction = await db.Auctions.SingleOrDefaultAsync(a => a.Id == command.AuctionId, ct)
            ?? throw new NotFoundException("Leilão não encontrado.");

        if (auction.Status != AuctionStatus.Open || now >= auction.EndsAt)
            throw new ConflictException("Leilão encerrado.");
        if (auction.CreatorParticipantId == participantId)
            throw new ForbiddenException("O criador não pode dar lance no próprio leilão.");

        // Repetir o mesmo lance que já lidera (retentativa de rede) devolve o resultado, sem reservar de novo.
        var isLeader = auction.LeaderParticipantId == participantId;
        if (isLeader && auction.CurrentBidAmount == command.Amount)
            return await Repetido(auction, participantId, ct);

        var minimum = auction.NextMinimumBid();
        if (command.Amount < minimum)
            throw new ConflictException($"Lance mínimo atual: {minimum}.");

        // A sessão pode ter sido expurgada (ou o banco refeito) enquanto o token ainda valia: é falta de sessão, não erro interno.
        var participant = await db.Participants.SingleOrDefaultAsync(p => p.Id == participantId, ct)
            ?? throw new UnauthorizedException("Sessão ausente ou expirada.");

        // Quem já lidera só reserva a diferença: o que já está reservado continua valendo.
        var toHold = command.Amount - (isLeader ? auction.CurrentBidAmount!.Value : 0);
        if (participant.AvailableCredits < toHold)
            throw new BadRequestException("Saldo insuficiente.");

        if (auction.LeaderParticipantId is { } previousId && previousId != participantId)
        {
            var previous = await db.Participants.SingleAsync(p => p.Id == previousId, ct);
            previous.AvailableCredits += auction.CurrentBidAmount!.Value;
            db.Publish(new OutbidEvent(previousId, auction.Id, auction.CurrentBidAmount.Value, command.Amount));
            db.CreditEntries.Add(new CreditEntry
            {
                ParticipantId = previousId,
                Type = CreditEntryType.BidRelease,
                Amount = auction.CurrentBidAmount.Value,
                AuctionId = auction.Id,
            });
        }

        participant.AvailableCredits -= toHold;
        // Pelo DbSet, explícito; pela navegação também entraria como Added, porque o Id é ValueGeneratedNever (ver OnModelCreating).
        db.CreditEntries.Add(new CreditEntry { ParticipantId = participantId, Type = CreditEntryType.BidHold, Amount = -toHold, AuctionId = auction.Id });

        var bid = new Bid { AuctionId = auction.Id, ParticipantId = participantId, Amount = command.Amount, PlacedAt = now };
        db.Bids.Add(bid);

        auction.CurrentBidAmount = command.Amount;
        auction.LeaderParticipantId = participantId;

        // Anti-sniping: lance dentro da janela empurra o fim, até o teto de prorrogações; depois o leilão termina na hora marcada.
        if (auction.AntiSnipingWindowSeconds > 0 && auction.ExtensionsLeft > 0
            && auction.EndsAt - now <= TimeSpan.FromSeconds(auction.AntiSnipingWindowSeconds))
        {
            auction.EndsAt = auction.EndsAt.AddSeconds(auction.AntiSnipingExtensionSeconds);
            auction.ExtensionsUsed++;
        }

        db.Publish(new BidPlacedEvent(auction.Id, bid.Id, bid.Amount, participantId, participant.DisplayName, bid.PlacedAt, auction.EndsAt));

        return new Response(bid.Id, auction.Id, bid.Amount, bid.PlacedAt, auction.EndsAt, participant.AvailableCredits);
    }

    private async ValueTask<Response> Repetido(Auction auction, Guid participantId, CancellationToken ct)
    {
        var bid = await db.Bids.AsNoTracking()
            .Where(b => b.AuctionId == auction.Id && b.ParticipantId == participantId && b.Amount == auction.CurrentBidAmount)
            .SingleAsync(ct);
        var credits = await db.Participants.AsNoTracking().Where(p => p.Id == participantId).Select(p => p.AvailableCredits).SingleOrDefaultAsync(ct);
        return new Response(bid.Id, auction.Id, bid.Amount, bid.PlacedAt, auction.EndsAt, credits);
    }
}
