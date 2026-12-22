using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Infrastructure;
using Kane.Service.Infrastructure;
using Kane.Service.Services.Bots;
using Kane.Worker;
using Mediator;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Auctions = Kane.Service.Features.Auctions.Create;
using Prepare = Kane.Service.Features.Bots.Prepare;
using Purge = Kane.Service.Features.Maintenance.PurgeExpired;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

/// <summary>O Worker de mentira: o mesmo Mediator e o mesmo banco, com o contexto de sistema no lugar do HTTP.</summary>
[Collection(ApiCollection.Name)]
public sealed class BotsAndCleanupTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private sealed record Player(HttpClient Client, Guid Id);

    private IServiceProvider WorkerServices() => factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
    {
        s.AddScoped<SystemAuthenticationContext>();
        s.AddScoped<IAuthenticationContext>(sp => sp.GetRequiredService<SystemAuthenticationContext>());
        s.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
    })).Services;

    private static async Task<T> SendAsync<T>(IServiceProvider worker, ICommand<T> command)
    {
        using var scope = worker.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }

    private async Task<T> NoBancoAsync<T>(Func<KaneDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<KaneDbContext>());
    }

    private async Task<Player> NovoParticipanteAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return new Player(client, session.ParticipantId);
    }

    private static async Task<Guid> CriarLeilaoAsync(Player owner)
    {
        var http = await owner.Client.PostAsJsonAsync("/api/auctions", new Auctions.Command("Leilão de limpeza", null, 100, 10, 30), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;
    }

    private Task VencerSessaoAsync(Guid participantId) => NoBancoAsync(async db =>
        await db.Participants.Where(p => p.Id == participantId).ExecuteUpdateAsync(s => s.SetProperty(p => p.ExpiresAt, DateTimeOffset.UtcNow.AddHours(-1)), Ct));


    [Fact]
    public async Task Prepare_cria_os_bots_uma_vez_e_recarrega_quem_ficou_sem_saldo()
    {
        var worker = WorkerServices();
        var first = await SendAsync(worker, new Prepare.Command(3, 10_000, 2_000));
        var again = await SendAsync(worker, new Prepare.Command(3, 10_000, 2_000));

        Assert.Equal(3, first.Bots.Count);
        Assert.Equal(first.Bots.Select(b => b.Id).Order(), again.Bots.Select(b => b.Id).Order());
        // Outros testes gastam saldo dos mesmos bots no banco compartilhado: o que o Prepare garante é o piso, não o valor cheio.
        Assert.All(first.Bots, b => Assert.True(b.AvailableCredits >= 2_000));

        var poor = first.Bots[0].Id;
        await NoBancoAsync(async db => await db.Participants.Where(p => p.Id == poor).ExecuteUpdateAsync(s => s.SetProperty(p => p.AvailableCredits, 100L), Ct));

        var refilled = await SendAsync(worker, new Prepare.Command(3, 10_000, 2_000));

        Assert.Equal(10_000, refilled.Bots.Single(b => b.Id == poor).AvailableCredits);
        // O banco é compartilhado entre os testes: procura a recarga desta passada pelo valor, não a única do bot.
        Assert.True(await NoBancoAsync(db => db.CreditEntries.AnyAsync(c => c.ParticipantId == poor && c.Type == CreditEntryType.Refill && c.Amount == 9_900, Ct)));
        Assert.All(await NoBancoAsync(db => db.Participants.Where(p => p.IsBot).ToListAsync(Ct)),
            p => Assert.StartsWith("Bot ", p.DisplayName));
    }

    [Fact]
    public async Task Ciclos_do_bot_criam_leiloes_e_dao_lances_pelas_mesmas_regras()
    {
        // Meta alta: o banco é compartilhado e já tem leilões abertos de outros testes; assim o bot sempre cria um por ciclo.
        var settings = new BotSettings { Count = 4, TargetOpenAuctions = 1_000, BidChance = 1 };
        var worker = WorkerServices();
        var runner = new BotRunner(worker.GetRequiredService<IServiceScopeFactory>(), settings, new BotStrategy(settings), TimeProvider.System, NullLogger<BotRunner>.Instance);
        var random = new Random(7);

        for (var i = 0; i < 6; i++)
            await runner.RunOnceAsync(random, Ct);

        var botAuctions = await NoBancoAsync(db => db.Auctions.CountAsync(a => a.CreatorParticipant!.IsBot, Ct));
        var botBids = await NoBancoAsync(db => db.Bids.Where(b => b.Participant.IsBot).ToListAsync(Ct));
        Assert.True(botAuctions >= 3);
        Assert.NotEmpty(botBids);
        var ownBid = await NoBancoAsync(db => db.Bids.AnyAsync(b => b.Auction.CreatorParticipantId == b.ParticipantId, Ct));
        Assert.False(ownBid);
    }


    [Fact]
    public async Task Bot_responde_a_pergunta_feita_no_leilao_dele()
    {
        var settings = new BotSettings { Count = 4, TargetOpenAuctions = 1_000, BidChance = 0 };
        var worker = WorkerServices();
        var runner = new BotRunner(worker.GetRequiredService<IServiceScopeFactory>(), settings, new BotStrategy(settings), TimeProvider.System, NullLogger<BotRunner>.Instance);
        await runner.RunOnceAsync(new Random(3), Ct);
        var auctionId = await NoBancoAsync(db => db.Auctions.Where(a => a.CreatorParticipant!.IsBot).OrderByDescending(a => a.CreatedAt).Select(a => a.Id).FirstAsync(Ct));
        var ana = await NovoParticipanteAsync();
        var http = await ana.Client.PostAsJsonAsync($"/api/auctions/{auctionId}/questions", new { text = "Está funcionando?" }, Ct);
        var questionId = (await http.Content.ReadFromJsonAsync<Kane.Service.Features.Questions.Ask.Response>(Ct))!.Id;
        // A resposta espera a pergunta "envelhecer" alguns segundos; aqui o relógio anda de uma vez.
        await NoBancoAsync(async db => await db.Questions.Where(q => q.Id == questionId).ExecuteUpdateAsync(s => s.SetProperty(q => q.CreatedAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct));

        await runner.RunOnceAsync(new Random(3), Ct);

        var answered = await NoBancoAsync(db => db.Questions.AsNoTracking().SingleAsync(q => q.Id == questionId, Ct));
        Assert.False(string.IsNullOrWhiteSpace(answered.Answer));
    }

    [Fact]
    public async Task Sessao_vencida_e_sem_vinculos_e_apagada_com_o_extrato()
    {
        var ana = await NovoParticipanteAsync();
        await VencerSessaoAsync(ana.Id);

        var result = await SendAsync(WorkerServices(), new Purge.Command());

        Assert.True(result.ParticipantsRemoved >= 1);
        Assert.False(await NoBancoAsync(db => db.Participants.AnyAsync(p => p.Id == ana.Id, Ct)));
        Assert.False(await NoBancoAsync(db => db.CreditEntries.AnyAsync(c => c.ParticipantId == ana.Id, Ct)));
    }

    [Fact]
    public async Task Sessao_vencida_que_lidera_leilao_aberto_espera()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);
        await VencerSessaoAsync(ana.Id);
        await VencerSessaoAsync(dono.Id);

        await SendAsync(WorkerServices(), new Purge.Command());

        Assert.True(await NoBancoAsync(db => db.Participants.AnyAsync(p => p.Id == ana.Id, Ct)));
        Assert.True(await NoBancoAsync(db => db.Participants.AnyAsync(p => p.Id == dono.Id, Ct)));
    }

    [Fact]
    public async Task Leilao_encerrado_ha_mais_de_um_dia_sai_com_os_lances_e_depois_as_sessoes()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);
        await NoBancoAsync(async db => await db.Auctions.Where(a => a.Id == leilao).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, AuctionStatus.Closed).SetProperty(a => a.ClosedAt, DateTimeOffset.UtcNow.AddDays(-2)), Ct));
        await VencerSessaoAsync(ana.Id);
        await VencerSessaoAsync(dono.Id);

        var result = await SendAsync(WorkerServices(), new Purge.Command());

        Assert.True(result.AuctionsRemoved >= 1);
        Assert.False(await NoBancoAsync(db => db.Auctions.AnyAsync(a => a.Id == leilao, Ct)));
        Assert.False(await NoBancoAsync(db => db.Bids.AnyAsync(b => b.AuctionId == leilao, Ct)));
        Assert.False(await NoBancoAsync(db => db.Participants.AnyAsync(p => p.Id == ana.Id || p.Id == dono.Id, Ct)));
    }

    [Fact]
    public async Task Leilao_encerrado_ha_pouco_continua_visivel()
    {
        var dono = await NovoParticipanteAsync();
        var leilao = await CriarLeilaoAsync(dono);
        await NoBancoAsync(async db => await db.Auctions.Where(a => a.Id == leilao).ExecuteUpdateAsync(s => s
            .SetProperty(a => a.Status, AuctionStatus.Closed).SetProperty(a => a.ClosedAt, DateTimeOffset.UtcNow.AddHours(-2)), Ct));

        await SendAsync(WorkerServices(), new Purge.Command());

        Assert.True(await NoBancoAsync(db => db.Auctions.AnyAsync(a => a.Id == leilao, Ct)));
    }

    [Fact]
    public async Task Bot_nunca_e_apagado_mesmo_com_a_data_vencida()
    {
        var worker = WorkerServices();
        var bots = await SendAsync(worker, new Prepare.Command(2, 10_000, 2_000));
        var bot = bots.Bots[0].Id;
        await VencerSessaoAsync(bot);

        await SendAsync(worker, new Purge.Command());

        Assert.True(await NoBancoAsync(db => db.Participants.AnyAsync(p => p.Id == bot, Ct)));
    }
}
