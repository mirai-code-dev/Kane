using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Common.Enums;
using Kane.Database;
using Kane.Infrastructure;
using Kane.Service.Exceptions;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Auctions = Kane.Service.Features.Auctions.Create;
using Close = Kane.Service.Features.Auctions.CloseExpired;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

/// <summary>O encerramento é do Worker: aqui o Api hospeda o mesmo Mediator com o contexto de sistema no lugar do HTTP.</summary>
[Collection(ApiCollection.Name)]
public sealed class CloseExpiredTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private WorkerHost AsWorker() => new(factory);

    private sealed class WorkerHost(KaneApiFactory factory)
    {
        private readonly Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program> _worker = factory.WithWebHostBuilder(b =>
            b.ConfigureTestServices(s =>
            {
                s.AddScoped<IAuthenticationContext, SystemAuthenticationContext>();
                // Este host só imita o Worker: quem entrega os eventos é o dispatcher do host principal.
                s.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
            }));

        public async Task<Close.Response> SendAsync(Close.Command command)
        {
            using var scope = _worker.Services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ISender>().Send(command, Ct);
        }
    }

    private async Task<(HttpClient Client, Guid Id)> NovoParticipanteAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return (client, session.ParticipantId);
    }

    private async Task<Guid> CriarLeilaoAsync(HttpClient owner)
    {
        var http = await owner.PostAsJsonAsync("/api/auctions", new Auctions.Command("Leilão de teste", null, 100, 10, 30), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;
    }

    private async Task VencerAsync(Guid auctionId)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<KaneDbContext>().Auctions.Where(a => a.Id == auctionId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.EndsAt, DateTimeOffset.UtcNow.AddSeconds(-5)), Ct);
    }

    private async Task<(AuctionStatus Status, DateTimeOffset? ClosedAt)> EstadoAsync(Guid auctionId)
    {
        using var scope = factory.Services.CreateScope();
        var a = await scope.ServiceProvider.GetRequiredService<KaneDbContext>().Auctions.AsNoTracking().SingleAsync(x => x.Id == auctionId, Ct);
        return (a.Status, a.ClosedAt);
    }

    [Fact]
    public async Task Encerra_so_os_vencidos_e_deixa_o_lider_como_vencedor()
    {
        var (dono, _) = await NovoParticipanteAsync();
        var (ana, anaId) = await NovoParticipanteAsync();
        var vencido = await CriarLeilaoAsync(dono);
        var aberto = await CriarLeilaoAsync(dono);
        await ana.PostAsJsonAsync($"/api/auctions/{vencido}/bids", new { amount = 100 }, Ct);
        await VencerAsync(vencido);

        var result = await AsWorker().SendAsync(new Close.Command());

        Assert.True(result.Closed >= 1);
        var (status, closedAt) = await EstadoAsync(vencido);
        Assert.Equal(AuctionStatus.Closed, status);
        Assert.NotNull(closedAt);
        Assert.Equal(AuctionStatus.Open, (await EstadoAsync(aberto)).Status);
        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<KaneDbContext>().Auctions.AsNoTracking().SingleAsync(a => a.Id == vencido, Ct);
        Assert.Equal(anaId, saved.LeaderParticipantId);
    }

    [Fact]
    public async Task Encerrar_devolve_ao_vencedor_a_sobra_do_teto()
    {
        var (dono, _) = await NovoParticipanteAsync();
        var (ana, anaId) = await NovoParticipanteAsync();
        var (bia, _) = await NovoParticipanteAsync();
        var leilao = await CriarLeilaoAsync(dono);
        await ana.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100, maxAmount = 200 }, Ct);
        await bia.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 110 }, Ct); // coberto: o preço sobe para 120
        await VencerAsync(leilao);

        await AsWorker().SendAsync(new Close.Command());

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();
        Assert.Equal(9_880, await db.Participants.Where(p => p.Id == anaId).Select(p => p.AvailableCredits).SingleAsync(Ct)); // pagou só 120
        Assert.Equal(80, (await db.CreditEntries.SingleAsync(c => c.ParticipantId == anaId && c.Type == CreditEntryType.BidRelease, Ct)).Amount);
    }

    [Fact]
    public async Task Rodar_de_novo_nao_encerra_nada_a_mais()
    {
        var (dono, _) = await NovoParticipanteAsync();
        var vencido = await CriarLeilaoAsync(dono);
        await VencerAsync(vencido);
        var worker = AsWorker();
        await worker.SendAsync(new Close.Command());
        var primeiroFechamento = (await EstadoAsync(vencido)).ClosedAt;

        var segunda = await worker.SendAsync(new Close.Command());

        Assert.Equal(0, segunda.Closed);
        Assert.Equal(primeiroFechamento, (await EstadoAsync(vencido)).ClosedAt);
    }

    [Fact]
    public async Task Leilao_encerrado_nao_aceita_lance()
    {
        var (dono, _) = await NovoParticipanteAsync();
        var (ana, _) = await NovoParticipanteAsync();
        var vencido = await CriarLeilaoAsync(dono);
        await VencerAsync(vencido);
        await AsWorker().SendAsync(new Close.Command());

        var http = await ana.PostAsJsonAsync($"/api/auctions/{vencido}/bids", new { amount = 100 }, Ct);

        Assert.Equal(HttpStatusCode.Conflict, http.StatusCode);
    }

    [Fact]
    public async Task Sem_contexto_de_sistema_o_comando_e_negado()
    {
        using var scope = factory.Services.CreateScope();

        await Assert.ThrowsAsync<UnauthorizedException>(async () =>
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Close.Command(), Ct));
    }
}
