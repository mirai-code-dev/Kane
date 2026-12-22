using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Events;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Bids.Place;

/// <summary>Tudo na mesma transação. Corrida entre dois lances: o <c>RowVersion</c> (do leilão e dos participantes) deixa só um gravar;
/// o outro vira 409 e tenta de novo.</summary>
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

        var ceiling = command.MaxAmount ?? command.Amount;
        var isLeader = auction.LeaderParticipantId == participantId;
        var held = auction.LeaderMaxBid ?? auction.CurrentBidAmount ?? 0;

        // Repetir o mesmo lance que já lidera (retentativa de rede) devolve o resultado, sem reservar de novo.
        if (isLeader && auction.CurrentBidAmount == command.Amount && held == ceiling)
            return await Repetido(auction, participantId, ct);

        var minimum = auction.NextMinimumBid();
        if (command.Amount < minimum)
            throw new ConflictException($"Lance mínimo atual: {minimum}.");
        if (isLeader && ceiling < held)
            throw new ConflictException($"Seu limite atual já é {held}.");

        // A sessão pode ter sido expurgada (ou o banco refeito) enquanto o token ainda valia: é falta de sessão, não erro interno.
        var participant = await db.Participants.SingleOrDefaultAsync(p => p.Id == participantId, ct)
            ?? throw new UnauthorizedException("Sessão ausente ou expirada.");

        // Reserva-se o teto, não o lance: é ele que o sistema pode ter de pagar enquanto o participante lidera.
        // Quem já lidera só reserva a diferença: o que já está reservado continua valendo.
        var toHold = ceiling - (isLeader ? held : 0);
        if (participant.AvailableCredits < toHold)
            throw new BadRequestException("Saldo insuficiente.");

        var rival = auction.LeaderParticipantId is { } rivalId && rivalId != participantId
            ? await db.Participants.SingleAsync(p => p.Id == rivalId, ct)
            : null;

        // Anti-sniping: lance dentro da janela empurra o fim, até o teto de prorrogações; depois o leilão termina na hora marcada.
        if (auction.AntiSnipingWindowSeconds > 0 && auction.ExtensionsLeft > 0
            && auction.EndsAt - now <= TimeSpan.FromSeconds(auction.AntiSnipingWindowSeconds))
        {
            auction.EndsAt = auction.EndsAt.AddSeconds(auction.AntiSnipingExtensionSeconds);
            auction.ExtensionsUsed++;
        }

        var bid = Record(auction, participant, command.Amount, isAuto: false, now);

        // O teto rival vale até ele: quem passa dele leva o leilão; quem não passa, perde na hora e o rival sobe só o necessário.
        var wins = rival is null || ceiling > held;
        if (wins)
        {
            if (rival is not null)
                Release(auction, rival, held, ceiling);

            Hold(participant, auction, toHold);
            var price = rival is null ? command.Amount : Math.Max(command.Amount, Math.Min(ceiling, held + auction.MinIncrement));
            if (price > command.Amount)
                Record(auction, participant, price, isAuto: true, now);

            auction.CurrentBidAmount = price;
            auction.LeaderParticipantId = participantId;
            auction.LeaderMaxBid = ceiling;
            return new Response(
                bid.Id, auction.Id, command.Amount, now, auction.EndsAt, participant.AvailableCredits, price, IsLeader: true);
        }

        var covered = Math.Min(held, ceiling + auction.MinIncrement);
        Record(auction, rival!, covered, isAuto: true, now);
        auction.CurrentBidAmount = covered;
        return new Response(
            bid.Id, auction.Id, command.Amount, now, auction.EndsAt, participant.AvailableCredits, covered, IsLeader: false);
    }

    private Bid Record(Auction auction, Participant who, long amount, bool isAuto, DateTimeOffset now)
    {
        var bid = new Bid { AuctionId = auction.Id, ParticipantId = who.Id, Amount = amount, PlacedAt = now, IsAuto = isAuto };
        db.Bids.Add(bid);
        db.Publish(new BidPlacedEvent(auction.Id, bid.Id, amount, who.Id, who.DisplayName, now, auction.EndsAt, isAuto));
        return bid;
    }

    private void Hold(Participant participant, Auction auction, long amount)
    {
        if (amount == 0)
            return;
        participant.AvailableCredits -= amount;
        // Pelo DbSet, explícito; pela navegação também entraria como Added, porque o Id é ValueGeneratedNever (ver OnModelCreating).
        db.CreditEntries.Add(
            new CreditEntry { ParticipantId = participant.Id, Type = CreditEntryType.BidHold, Amount = -amount, AuctionId = auction.Id });
    }

    private void Release(Auction auction, Participant previous, long held, long newAmount)
    {
        previous.AvailableCredits += held;
        db.Publish(new OutbidEvent(previous.Id, auction.Id, held, newAmount, held));
        db.CreditEntries.Add(
            new CreditEntry { ParticipantId = previous.Id, Type = CreditEntryType.BidRelease, Amount = held, AuctionId = auction.Id });
    }

    private async ValueTask<Response> Repetido(Auction auction, Guid participantId, CancellationToken ct)
    {
        var bid = await db.Bids.AsNoTracking()
            .Where(b => b.AuctionId == auction.Id && b.ParticipantId == participantId && b.Amount == auction.CurrentBidAmount)
            .OrderByDescending(b => b.Id)
            .FirstAsync(ct);
        var credits = await db.Participants.AsNoTracking()
            .Where(p => p.Id == participantId).Select(p => p.AvailableCredits).SingleOrDefaultAsync(ct);
        return new Response(bid.Id, auction.Id, bid.Amount, bid.PlacedAt, auction.EndsAt, credits, bid.Amount, IsLeader: true);
    }
}
