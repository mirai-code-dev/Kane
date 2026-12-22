using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Service.Services.Participants;
using Mediator;
using Microsoft.EntityFrameworkCore;

namespace Kane.Service.Features.Bots.Prepare;

public sealed class Handler(KaneDbContext db, TimeProvider clock, IDisplayNameGenerator names) : ICommandHandler<Command, Response>
{
    private const int MaxNameLength = 40;

    public async ValueTask<Response> Handle(Command command, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var bots = await db.Participants.Where(p => p.IsBot).OrderBy(p => p.CreatedAt).ThenBy(p => p.Id).Take(command.Count).ToListAsync(ct);

        // Falta bot: cria. O nome diz que é bot, para ninguém confundir com uma pessoa na demonstração.
        for (var i = bots.Count; i < command.Count; i++)
        {
            var name = $"Bot {names.Next()}";
            var bot = new Participant
            {
                DisplayName = name.Length > MaxNameLength ? name[..MaxNameLength] : name,
                AvailableCredits = command.Credits,
                IsBot = true,
                ExpiresAt = now.AddYears(10), // não expira com a sessão: o expurgo ignora bots
            };
            bot.CreditEntries.Add(new CreditEntry { Type = CreditEntryType.InitialGrant, Amount = command.Credits });
            db.Participants.Add(bot);
            bots.Add(bot);
        }

        // Saldo baixo: recarrega até o valor cheio, com lançamento no extrato.
        foreach (var bot in bots.Where(b => b.AvailableCredits < command.RefillBelow))
        {
            var amount = command.Credits - bot.AvailableCredits;
            bot.AvailableCredits += amount;
            db.CreditEntries.Add(new CreditEntry { ParticipantId = bot.Id, Type = CreditEntryType.Refill, Amount = amount });
        }

        return new Response([.. bots.Select(b => new BotInfo(b.Id, b.AvailableCredits))]);
    }
}
