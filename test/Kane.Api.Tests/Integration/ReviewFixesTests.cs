using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Common.Enums;
using Kane.Database;
using Kane.Database.Entities;
using Kane.Infrastructure;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Auctions = Kane.Service.Features.Auctions.Create;
using Bids = Kane.Service.Features.Bids.Place;
using Close = Kane.Service.Features.Auctions.CloseExpired;
using Prepare = Kane.Service.Features.Bots.Prepare;
using Purge = Kane.Service.Features.Maintenance.PurgeExpired;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

/// <summary>Cada teste aqui nasceu de um achado da revisão de código.</summary>
[Collection(ApiCollection.Name)]
public sealed class ReviewFixesTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private sealed record Player(HttpClient Client, Guid Id);

    private async Task<Player> NovoParticipanteAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return new Player(client, session.ParticipantId);
    }

    private static async Task<Guid> CriarLeilaoAsync(Player owner)
    {
        var http = await owner.Client.PostAsJsonAsync("/api/auctions", new Auctions.Command("Leilão da revisão", null, 100, 10, 30), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;
    }

    private async Task<T> NoBancoAsync<T>(Func<KaneDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<KaneDbContext>());
    }

    private IServiceProvider WorkerServices() => factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
    {
        s.AddScoped<IAuthenticationContext, SystemAuthenticationContext>();
        s.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
    })).Services;

    private static async Task<T> SendAsync<T>(IServiceProvider worker, ICommand<T> command)
    {
        using var scope = worker.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
    }

    [Fact]
    public async Task Lance_de_sessao_cujo_participante_sumiu_devolve_401_e_nao_500()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await NoBancoAsync(async db => await db.Participants.Where(p => p.Id == ana.Id).ExecuteDeleteAsync(Ct));

        var http = await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
    }

    [Fact]
    public async Task Encerramento_preenche_a_data_de_alteracao_e_fecha_cada_leilao_vencido()
    {
        var dono = await NovoParticipanteAsync();
        var (a, b) = (await CriarLeilaoAsync(dono), await CriarLeilaoAsync(dono));
        await NoBancoAsync(async db => await db.Auctions.Where(x => x.Id == a || x.Id == b)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.EndsAt, DateTimeOffset.UtcNow.AddSeconds(-5)), Ct));

        var result = await SendAsync(WorkerServices(), new Close.Command());

        Assert.True(result.Closed >= 2);
        var closed = await NoBancoAsync(db => db.Auctions.AsNoTracking().Where(x => x.Id == a || x.Id == b).ToListAsync(Ct));
        Assert.All(closed, x =>
        {
            Assert.Equal(AuctionStatus.Closed, x.Status);
            Assert.NotNull(x.ClosedAt);
            Assert.NotNull(x.UpdatedAt); // o UPDATE condicional não passa pelo interceptor: a data é preenchida no handler
        });
    }

    [Fact]
    public async Task Chave_de_idempotencia_de_outra_operacao_falha_alto_em_vez_de_devolver_resposta_errada()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var key = Bids.Command.For(ana.Id, leilao, 100).IdempotencyKey;
        await NoBancoAsync(async db =>
        {
            db.IdempotencyRecords.Add(new IdempotencyRecord { Key = key, Operation = "OutraOperacao", Response = "{}" });
            await db.SaveChangesAsync(Ct);
            return 0;
        });

        var http = await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);

        Assert.Equal(HttpStatusCode.InternalServerError, http.StatusCode);
        Assert.Equal(0, await NoBancoAsync(db => db.Bids.CountAsync(x => x.AuctionId == leilao, Ct)));
    }

    [Fact]
    public async Task Expurgo_remove_recarga_antiga_de_bot_e_mantem_a_recente()
    {
        var worker = WorkerServices();
        var bots = await SendAsync(worker, new Prepare.Command(2, 10_000, 2_000));
        var bot = bots.Bots[0].Id;
        var (velha, recente) = (Guid.NewGuid(), Guid.NewGuid());
        await NoBancoAsync(async db =>
        {
            db.CreditEntries.Add(new CreditEntry { Id = velha, ParticipantId = bot, Type = CreditEntryType.Refill, Amount = 1 });
            db.CreditEntries.Add(new CreditEntry { Id = recente, ParticipantId = bot, Type = CreditEntryType.Refill, Amount = 1 });
            await db.SaveChangesAsync(Ct);
            await db.CreditEntries.Where(c => c.Id == velha).ExecuteUpdateAsync(s => s.SetProperty(c => c.CreatedAt, DateTimeOffset.UtcNow.AddDays(-9)), Ct);
            return 0;
        });

        await SendAsync(worker, new Purge.Command());

        Assert.False(await NoBancoAsync(db => db.CreditEntries.AnyAsync(c => c.Id == velha, Ct)));
        Assert.True(await NoBancoAsync(db => db.CreditEntries.AnyAsync(c => c.Id == recente, Ct)));
    }
}
