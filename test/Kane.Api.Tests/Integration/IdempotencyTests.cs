using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Database;
using Kane.Infrastructure;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Auctions = Kane.Service.Features.Auctions.Create;
using Bids = Kane.Service.Features.Bids.Place;
using Purge = Kane.Service.Features.Maintenance.PurgeExpired;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class IdempotencyTests(KaneApiFactory factory)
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
        var http = await owner.Client.PostAsJsonAsync("/api/auctions", new Auctions.Command("Leilão idempotente", null, 100, 10, 30), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;
    }

    private static Task<HttpResponseMessage> DarLanceAsync(Player p, Guid auctionId, long amount) =>
        p.Client.PostAsJsonAsync($"/api/auctions/{auctionId}/bids", new { amount }, Ct);

    private async Task<T> NoBancoAsync<T>(Func<KaneDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<KaneDbContext>());
    }

    private Task<long> SaldoAsync(Player p) =>
        NoBancoAsync(db => db.Participants.Where(x => x.Id == p.Id).Select(x => x.AvailableCredits).SingleAsync(Ct));

    [Fact]
    public async Task Retentativa_do_mesmo_lance_devolve_a_mesma_resposta_e_grava_uma_vez()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var primeiro = await (await DarLanceAsync(ana, leilao, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        var repetido = await DarLanceAsync(ana, leilao, 100);

        Assert.Equal(HttpStatusCode.Created, repetido.StatusCode);
        Assert.Equal(primeiro, await repetido.Content.ReadFromJsonAsync<Bids.Response>(Ct));
        Assert.Equal(1, await NoBancoAsync(db => db.Bids.CountAsync(b => b.AuctionId == leilao, Ct)));
        Assert.Equal(9_900, await SaldoAsync(ana));
    }

    [Fact]
    public async Task Retentativa_atrasada_depois_de_ser_coberto_devolve_o_resultado_original()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var primeiro = await (await DarLanceAsync(ana, leilao, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);
        await DarLanceAsync(bia, leilao, 110);

        var atrasado = await DarLanceAsync(ana, leilao, 100);

        // Sem idempotência seria 409 ("lance mínimo 120"); com ela, é a resposta do lance que de fato aconteceu.
        Assert.Equal(HttpStatusCode.Created, atrasado.StatusCode);
        Assert.Equal(primeiro!.BidId, (await atrasado.Content.ReadFromJsonAsync<Bids.Response>(Ct))!.BidId);
        Assert.Equal(10_000, await SaldoAsync(ana)); // a reserva continua devolvida: nada foi reservado de novo
    }

    [Fact]
    public async Task Chave_fica_gravada_no_banco_junto_com_o_efeito()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var bid = await (await DarLanceAsync(ana, leilao, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        var gravada = await NoBancoAsync(db => db.IdempotencyRecords.AnyAsync(r => r.Response.Contains(bid!.BidId.ToString()), Ct));

        Assert.True(gravada);
    }

    [Fact]
    public async Task Lance_recusado_nao_grava_chave_e_pode_ser_refeito_depois()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        // 50 está abaixo do mínimo (100): 409, rollback, nada de chave.
        Assert.Equal(HttpStatusCode.Conflict, (await DarLanceAsync(ana, leilao, 50)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await DarLanceAsync(ana, leilao, 50)).StatusCode);

        Assert.Equal(0, await NoBancoAsync(db => db.IdempotencyRecords.CountAsync(r => r.Response.Contains(leilao.ToString()), Ct)));
    }

    [Fact]
    public async Task Lances_identicos_simultaneos_resultam_em_um_unico_lance()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        var respostas = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => DarLanceAsync(ana, leilao, 100)));

        Assert.All(respostas, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.Created, HttpStatusCode.Conflict }));
        var criados = await Task.WhenAll(respostas.Where(r => r.StatusCode == HttpStatusCode.Created).Select(r => r.Content.ReadFromJsonAsync<Bids.Response>(Ct)));
        Assert.NotEmpty(criados);
        Assert.Single(criados.Select(c => c!.BidId).Distinct());
        Assert.Equal(1, await NoBancoAsync(db => db.Bids.CountAsync(b => b.AuctionId == leilao, Ct)));
        Assert.Equal(9_900, await SaldoAsync(ana));
    }

    [Fact]
    public async Task Expurgo_remove_so_o_que_passou_da_retencao()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var antigo = await CriarLeilaoAsync(dono);
        var recente = await CriarLeilaoAsync(dono);
        await DarLanceAsync(ana, antigo, 100);
        await DarLanceAsync(ana, recente, 100);
        // Espera o dispatcher entregar os eventos dos dois leilões: o expurgo só apaga o já entregue.
        await Task.Delay(1_500, Ct);
        await NoBancoAsync(async db =>
        {
            var velho = DateTimeOffset.UtcNow.AddDays(-9);
            await db.IdempotencyRecords.Where(r => r.Response.Contains(antigo.ToString())).ExecuteUpdateAsync(s => s.SetProperty(r => r.CreatedAt, velho), Ct);
            await db.OutboxMessages.Where(m => m.Payload.Contains(antigo.ToString())).ExecuteUpdateAsync(s => s.SetProperty(m => m.ProcessedAt, velho), Ct);
            return 0;
        });

        using var worker = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddScoped<IAuthenticationContext, SystemAuthenticationContext>();
            s.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
        }));
        using (var scope = worker.Services.CreateScope())
        {
            var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Purge.Command(), Ct);
            Assert.True(result.IdempotencyKeysRemoved >= 1);
            Assert.True(result.OutboxMessagesRemoved >= 1);
        }

        Assert.False(await NoBancoAsync(db => db.IdempotencyRecords.AnyAsync(r => r.Response.Contains(antigo.ToString()), Ct)));
        Assert.True(await NoBancoAsync(db => db.IdempotencyRecords.AnyAsync(r => r.Response.Contains(recente.ToString()), Ct)));
        Assert.False(await NoBancoAsync(db => db.OutboxMessages.AnyAsync(m => m.Payload.Contains(antigo.ToString()), Ct)));
        Assert.True(await NoBancoAsync(db => db.OutboxMessages.AnyAsync(m => m.Payload.Contains(recente.ToString()), Ct)));
    }
}
