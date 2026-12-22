using Kane.Service.Services.Bots;

namespace Kane.Service.Tests.Services;

public class BotStrategyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();

    private static BotView[] Bots(long credits = 10_000) => [new(A, credits), new(B, credits), new(C, credits)];

    private static AuctionView Auction(Guid? creator = null, Guid? leader = null, long next = 100, long increment = 10, DateTimeOffset? endsAt = null) =>
        new(Guid.NewGuid(), creator ?? Guid.NewGuid(), leader, next, increment, endsAt ?? Now.AddMinutes(5));

    private static BotStrategy Strategy(double bidChance = 1, int target = 0) =>
        new(new BotSettings { BidChance = bidChance, TargetOpenAuctions = target });

    [Fact]
    public void Sem_bots_nao_faz_nada() =>
        Assert.Empty(Strategy(target: 5).Plan([], [], new Random(1), Now));

    [Fact]
    public void Cria_leilao_quando_ha_menos_abertos_que_a_meta()
    {
        var moves = Strategy(target: 3).Plan(Bots(), [Auction()], new Random(1), Now);

        var create = Assert.Single(moves.OfType<CreateAuctionMove>());
        Assert.Contains(create.BotId, new[] { A, B, C });
        Assert.InRange(create.StartingPrice, 50, 500);
        Assert.True(create.MinIncrement >= 5);
        Assert.InRange(create.DurationMinutes, 1, 3);
        Assert.False(string.IsNullOrWhiteSpace(create.Item.Title));
    }

    [Fact]
    public void Nao_cria_quando_a_meta_ja_foi_atingida() =>
        Assert.Empty(Strategy(bidChance: 0, target: 2).Plan(Bots(), [Auction(), Auction()], new Random(1), Now));

    [Fact]
    public void Chance_zero_nao_da_lance() =>
        Assert.Empty(Strategy(bidChance: 0).Plan(Bots(), [Auction()], new Random(1), Now));

    [Fact]
    public void Criador_e_lider_nunca_dao_lance_no_proprio_leilao()
    {
        var auction = Auction(creator: A, leader: B);

        for (var seed = 0; seed < 50; seed++)
        {
            var bid = Assert.Single(Strategy().Plan(Bots(), [auction], new Random(seed), Now).OfType<PlaceBidMove>());
            Assert.Equal(C, bid.BotId);
        }
    }

    [Fact]
    public void Lance_e_o_minimo_mais_zero_a_dois_incrementos()
    {
        var auction = Auction(next: 100, increment: 10);

        for (var seed = 0; seed < 50; seed++)
        {
            var bid = Assert.Single(Strategy().Plan(Bots(), [auction], new Random(seed), Now).OfType<PlaceBidMove>());
            Assert.Contains(bid.Amount, new long[] { 100, 110, 120 });
        }
    }

    [Fact]
    public void Bot_sem_saldo_para_o_minimo_nao_da_lance() =>
        Assert.Empty(Strategy().Plan(Bots(credits: 50), [Auction(next: 100)], new Random(1), Now).OfType<PlaceBidMove>());

    [Fact]
    public void Nao_aposta_em_leilao_cujo_prazo_ja_passou() =>
        Assert.Empty(Strategy().Plan(Bots(), [Auction(endsAt: Now.AddSeconds(-1))], new Random(1), Now).OfType<PlaceBidMove>());

    [Fact]
    public void Nunca_aposta_mais_do_que_o_saldo_dentro_do_mesmo_ciclo()
    {
        // Três leilões de 100 e bots com 150: cada bot só consegue pagar um deles.
        var auctions = new[] { Auction(next: 100), Auction(next: 100), Auction(next: 100), Auction(next: 100) };

        for (var seed = 0; seed < 50; seed++)
        {
            var bids = Strategy().Plan(Bots(credits: 150), auctions, new Random(seed), Now).OfType<PlaceBidMove>().ToList();
            foreach (var perBot in bids.GroupBy(b => b.BotId))
                Assert.True(perBot.Sum(b => b.Amount) <= 150, $"seed {seed}: {perBot.Key} apostou {perBot.Sum(b => b.Amount)}");
        }
    }
}

public class BotSettingsTests
{
    [Fact]
    public void Padrao_e_valido() => new BotSettings().EnsureValid();

    [Theory]
    [InlineData(0, 0.35)]
    [InlineData(51, 0.35)]
    [InlineData(5, 1.5)]
    [InlineData(5, -0.1)]
    public void Valores_fora_da_faixa_falham_na_subida(int count, double chance) =>
        Assert.Throws<InvalidOperationException>(() => new BotSettings { Count = count, BidChance = chance }.EnsureValid());

    [Fact]
    public void Recarga_acima_do_saldo_cheio_falha() =>
        Assert.Throws<InvalidOperationException>(() => new BotSettings { Credits = 100, RefillBelow = 200 }.EnsureValid());
}
