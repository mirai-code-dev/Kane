namespace Kane.Service.Services.Bots;

public sealed record BotView(Guid Id, long AvailableCredits);

public sealed record AuctionView(Guid Id, Guid CreatorId, Guid? LeaderId, long NextMinimumBid, long MinIncrement, DateTimeOffset EndsAt);

public abstract record BotMove;

public sealed record CreateAuctionMove(Guid BotId, Item Item, long StartingPrice, long MinIncrement, int DurationMinutes) : BotMove;

public sealed record PlaceBidMove(Guid BotId, Guid AuctionId, long Amount, long? MaxAmount = null) : BotMove;

public sealed record Item(string Title, string Description, string Category, string Condition);

/// <summary>Pura e sem I/O. Quem executa (e vê 409, saldo, corrida) é o Worker, pelos mesmos casos de uso de qualquer participante:
/// o bot nunca fura uma regra que o humano respeita.</summary>
public sealed class BotStrategy(BotSettings settings)
{
    private const double ProxyChance = 0.3;

    // Curtos de propósito: ninguém numa demonstração espera mais que isto para ver um leilão acabar.
    private const int MinDurationMinutes = 1;
    private const int MaxDurationMinutes = 3;

    private static readonly Item[] Catalog =
    [
        new("Relógio de bolso de 1923", "Corda manual, caixa de prata.", "Timepieces", "Restored"),
        new("Máquina de escrever Olivetti", "Funcionando, com fita nova.", "Collectibles", "Good"),
        new("Disco de vinil raro", "Prensagem original, capa em bom estado.", "Music", "Excellent"),
        new("Câmera analógica de 35 mm", "Com lente 50 mm e estojo de couro.", "Photography", "Good"),
        new("Mapa antigo de Lisboa", "Reprodução em papel de algodão.", "Maps", "Excellent"),
        new("Cadeira de design dos anos 60", "Madeira clara, estofado refeito.", "Furniture", "Restored"),
        new("Telefone de disco", "Preto, completo e funcionando.", "Electronics", "Good"),
        new("Rádio a válvula", "Recebe AM e ondas curtas.", "Electronics", "Worn"),
        new("Lampião de latão", "Para querosene, peça de coleção.", "Collectibles", "Worn"),
        new("Coleção de selos", "Cerca de 300 selos catalogados.", "Collectibles", "Excellent"),
        new("Bússola de marinheiro", "Latão e vidro, agulha firme.", "Maps", "Good"),
        new("Microscópio de laboratório", "Três objetivas e base de ferro.", "Science", "Good"),
        new("Toca-discos de 1972", "Correia nova, agulha incluída.", "Music", "Restored"),
        new("Globo terrestre de mesa", "Mapa político dos anos 50.", "Maps", "Worn"),
        new("Câmera de filme 8 mm", "Com projetor e três rolos.", "Photography", "Good"),
        new("Estante modular de nogueira", "Quatro módulos, prateleiras ajustáveis.", "Furniture", "Excellent"),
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

            // Parte dos bots usa o lance automático, para a demonstração mostrar o sistema cobrindo rivais.
            long? ceiling = random.NextDouble() < ProxyChance ? amount + random.Next(1, 5) * auction.MinIncrement : null;
            if (ceiling > credits[bot.Id])
                ceiling = null;

            credits[bot.Id] -= ceiling ?? amount;
            moves.Add(new PlaceBidMove(bot.Id, auction.Id, amount, ceiling));
        }

        return moves;
    }

    private static readonly string[] Replies =
    [
        "Sim, está como na descrição.",
        "Posso combinar a entrega com o vencedor depois do leilão.",
        "O estado é o que aparece na ficha; nada além do que está descrito.",
        "Obrigado pela pergunta! O lance mínimo e o incremento estão na tela do leilão.",
        "Funciona normalmente, é peça de uso real.",
    ];

    public string Reply(Random random) => Replies[random.Next(Replies.Length)];

    private static CreateAuctionMove NewAuction(Guid botId, Random random)
    {
        var item = Catalog[random.Next(Catalog.Length)];
        var starting = random.Next(5, 51) * 10L;            // 50 a 500
        var increment = Math.Max(5, starting / 10 / 5 * 5); // ~10% do preço, de 5 em 5
        return new CreateAuctionMove(botId, item, starting, increment, random.Next(MinDurationMinutes, MaxDurationMinutes + 1));
    }
}
