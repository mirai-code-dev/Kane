using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Api.Hubs;
using Kane.Database;
using Kane.Infrastructure;
using Kane.Service.Events;
using Kane.Service.Infrastructure;
using Mediator;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Auctions = Kane.Service.Features.Auctions.Create;
using Close = Kane.Service.Features.Auctions.CloseExpired;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class RealtimeTests(KaneApiFactory factory) : IAsyncDisposable
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(10);

    private readonly List<HubConnection> _connections = [];

    private sealed record Player(HttpClient Client, Guid Id, string Token);

    private async Task<Player> NovoParticipanteAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return new Player(client, session.ParticipantId, session.Token);
    }

    private async Task<Guid> CriarLeilaoAsync(Player owner)
    {
        var http = await owner.Client.PostAsJsonAsync("/api/auctions", new Auctions.Command("Leilão ao vivo", null, 100, 10, 30), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;
    }

    private HubConnection Conectar(string? token)
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, AuctionsHub.Path), o =>
            {
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                o.Transports = HttpTransportType.LongPolling;
                o.AccessTokenProvider = () => Task.FromResult(token);
            })
            .Build();
        _connections.Add(connection);
        return connection;
    }

    private static TaskCompletionSource<T> Esperar<T>(HubConnection connection, string method)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.On<T>(method, tcs.SetResult);
        return tcs;
    }

    [Fact]
    public async Task Quem_esta_no_grupo_recebe_o_lance_com_o_nome_do_lider()
    {
        var (dono, ana, plateia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var conexao = Conectar(plateia.Token);
        var recebido = Esperar<BidPlacedEvent>(conexao, "BidPlaced");
        await conexao.StartAsync(Ct);
        await conexao.InvokeAsync("JoinAuction", leilao, Ct);

        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);

        var evento = await recebido.Task.WaitAsync(Wait, Ct);
        Assert.Equal(leilao, evento.AuctionId);
        Assert.Equal(100, evento.Amount);
        Assert.Equal(ana.Id, evento.LeaderParticipantId);
        Assert.False(string.IsNullOrWhiteSpace(evento.LeaderDisplayName));
    }

    [Fact]
    public async Task Entrar_em_leilao_que_nao_existe_e_recusado()
    {
        var plateia = await NovoParticipanteAsync();
        var conexao = Conectar(plateia.Token);
        await conexao.StartAsync(Ct);

        var erro = await Assert.ThrowsAsync<HubException>(() => conexao.InvokeAsync<int>("JoinAuction", Guid.NewGuid(), Ct));

        Assert.Contains("não encontrado", erro.Message);
    }

    [Fact]
    public async Task Quem_perdeu_a_lideranca_recebe_o_aviso_so_para_ele()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);
        var conexaoAna = Conectar(ana.Token);
        var conexaoBia = Conectar(bia.Token);
        var paraAna = Esperar<OutbidEvent>(conexaoAna, "Outbid");
        var paraBia = Esperar<OutbidEvent>(conexaoBia, "Outbid");
        await conexaoAna.StartAsync(Ct);
        await conexaoBia.StartAsync(Ct);

        await bia.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 110 }, Ct);

        var evento = await paraAna.Task.WaitAsync(Wait, Ct);
        Assert.Equal((leilao, 100L, 110L), (evento.AuctionId, evento.YourAmount, evento.NewAmount));
        await Task.Delay(1_000, Ct);
        Assert.False(paraBia.Task.IsCompleted);
    }

    [Fact]
    public async Task Encerramento_feito_pelo_worker_chega_ao_cliente_pelo_outbox()
    {
        var (dono, ana, plateia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);
        var conexao = Conectar(plateia.Token);
        var recebido = Esperar<AuctionClosedEvent>(conexao, "AuctionClosed");
        await conexao.StartAsync(Ct);
        await conexao.InvokeAsync("JoinAuction", leilao, Ct);
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<KaneDbContext>().Auctions.Where(a => a.Id == leilao)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.EndsAt, DateTimeOffset.UtcNow.AddSeconds(-5)), Ct);
        }

        using var worker = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.AddScoped<IAuthenticationContext, SystemAuthenticationContext>();
            s.RemoveAll<Microsoft.Extensions.Hosting.IHostedService>();
        }));
        using (var scope = worker.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<ISender>().Send(new Close.Command(), Ct);

        var evento = await recebido.Task.WaitAsync(Wait, Ct);
        Assert.Equal(leilao, evento.AuctionId);
        Assert.Equal(ana.Id, evento.WinnerParticipantId);
        Assert.Equal(100, evento.WinningAmount);
    }

    [Fact]
    public async Task Lance_recusado_nao_publica_evento()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 5 }, Ct); // abaixo do mínimo: 409

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();
        Assert.Equal(0, await db.OutboxMessages.CountAsync(m => m.Payload.Contains(leilao.ToString()), Ct));
    }

    [Fact]
    public async Task Evento_entregue_fica_marcado_como_processado()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await ana.Client.PostAsJsonAsync($"/api/auctions/{leilao}/bids", new { amount = 100 }, Ct);

        var deadline = DateTime.UtcNow + Wait;
        var processado = false;
        while (!processado && DateTime.UtcNow < deadline)
        {
            await Task.Delay(200, Ct);
            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();
            processado = await db.OutboxMessages.AnyAsync(m => m.Payload.Contains(leilao.ToString()) && m.ProcessedAt != null, Ct);
        }

        Assert.True(processado);
    }

    [Fact]
    public async Task Hub_sem_token_recusa_a_conexao()
    {
        var conexao = Conectar(null);

        await Assert.ThrowsAnyAsync<Exception>(() => conexao.StartAsync(Ct));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var connection in _connections)
            await connection.DisposeAsync();
    }
}
