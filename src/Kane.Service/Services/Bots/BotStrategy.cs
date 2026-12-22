namespace Kane.Service.Services.Bots;

public sealed record BotView(Guid Id, long AvailableCredits);

public sealed record AuctionView(Guid Id, Guid CreatorId, Guid? LeaderId, long NextMinimumBid, long MinIncrement, DateTimeOffset EndsAt);

public abstract record BotMove;

public sealed record CreateAuctionMove(Guid BotId, string Title, string Description, long StartingPrice, long MinIncrement, int DurationMinutes) : BotMove;

public sealed record PlaceBidMove(Guid BotId, Guid AuctionId, long Amount) : BotMove;

/// <summary>
/// A política do bot, pura e sem I/O: recebe o que existe e devolve o que fazer. Quem executa (e vê erro de 409, saldo, corrida) é o
/// Worker, pelos mesmos casos de uso de qualquer participante, então o bot nunca fura uma regra que o participante humano respeita.
/// </summary>
public sealed class BotStrategy(BotSettings settings)
{
    private static readonly (string Title, string Description)[] Catalog =
    [
        ("Relógio de bolso de 1923", "Corda manual, caixa de prata."),
        ("Máquina de escrever Olivetti", "Funcionando, com fita nova."),
        ("Disco de vinil raro", "Prensagem original, capa em bom estado."),
        ("Câmera analógica de 35 mm", "Com lente 50 mm e estojo de couro."),
        ("Mapa antigo de Lisboa", "Reprodução em papel de algodão."),
        ("Cadeira de design dos anos 60", "Madeira clara, estofado refeito."),
        ("Telefone de disco", "Preto, completo e funcionando."),
        ("Rádio a válvula", "Recebe AM e ondas curtas."),
        ("Lampião de latão", "Para querosene, peça de coleção."),
        ("Coleção de selos", "Cerca de 300 selos catalogados."),
        ("Bússola de marinheiro", "Latão e vidro, agulha firme."),
        ("Microscópio de laboratório", "Três objetivas e base de ferro."),
    ];

    public IReadOnlyList<BotMove> Plan(IReadOnlyList<BotView> bots, IReadOnlyList<AuctionView> openAuctions, Random random, DateTimeOffset now)
    {
        var moves = new List<BotMove>();
        if (bots.Count == 0)
            return moves;

        if (openAuctions.Count < settings.TargetOpenAuctions)
            moves.Add(NewAuction(bots[random.Next(bots.Count)].Id, random));

        // Saldo "virtual" do ciclo: um bot que já apostou não aposta o mesmo dinheiro duas vezes.
        var credits = bots.ToDictionary(b => b.Id, b => b.AvailableCredits);
        foreach (var auction in openAuctions.Where(a => a.EndsAt > now))
        {
            if (random.NextDouble() >= settings.BidChance)
                continue;

            var candidates = bots.Where(b => b.Id != auction.CreatorId && b.Id != auction.LeaderId && credits[b.Id] >= auction.NextMinimumBid).ToList();
            if (candidates.Count == 0)
                continue;

            var bot = candidates[random.Next(candidates.Count)];
            var amount = auction.NextMinimumBid + random.Next(0, 3) * auction.MinIncrement;
            if (amount > credits[bot.Id])
                amount = auction.NextMinimumBid;

            credits[bot.Id] -= amount;
            moves.Add(new PlaceBidMove(bot.Id, auction.Id, amount));
        }

        return moves;
    }

    private static CreateAuctionMove NewAuction(Guid botId, Random random)
    {
        var (title, description) = Catalog[random.Next(Catalog.Length)];
        var starting = random.Next(5, 51) * 10L;            // 50 a 500
        var increment = Math.Max(5, starting / 10 / 5 * 5); // ~10% do preço, de 5 em 5
        return new CreateAuctionMove(botId, title, description, starting, increment, random.Next(2, 9));
    }
}
