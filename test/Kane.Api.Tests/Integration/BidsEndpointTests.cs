using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Common.Enums;
using Kane.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Auctions = Kane.Service.Features.Auctions.Create;
using Bids = Kane.Service.Features.Bids.Place;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class BidsEndpointTests(KaneApiFactory factory)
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

    private static async Task<Auctions.Response> CriarLeilaoAsync(Player owner, int duration = 30, int window = 30, int extension = 30, int maxExtensions = 10)
    {
        var http = await owner.Client.PostAsJsonAsync("/api/auctions",
            new Auctions.Command("Leilão de teste", null, 100, 10, duration, window, extension, maxExtensions), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!;
    }

    private static Task<HttpResponseMessage> DarLanceAsync(Player player, Guid auctionId, long amount) =>
        player.Client.PostAsJsonAsync($"/api/auctions/{auctionId}/bids", new { amount }, Ct);

    private static Task<HttpResponseMessage> DarLanceAutomaticoAsync(Player player, Guid auctionId, long amount, long maxAmount) =>
        player.Client.PostAsJsonAsync($"/api/auctions/{auctionId}/bids", new { amount, maxAmount }, Ct);

    private async Task<T> NoBancoAsync<T>(Func<KaneDbContext, Task<T>> query)
    {
        using var scope = factory.Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<KaneDbContext>());
    }

    private Task<long> SaldoAsync(Player p) =>
        NoBancoAsync(db => db.Participants.Where(x => x.Id == p.Id).Select(x => x.AvailableCredits).SingleAsync(Ct));

    [Fact]
    public async Task Primeiro_lance_reserva_o_valor_e_vira_lider()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        var http = await DarLanceAsync(ana, leilao.Id, 100);

        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        var bid = await http.Content.ReadFromJsonAsync<Bids.Response>(Ct);
        Assert.Equal(9_900, bid!.AvailableCredits);
        Assert.Equal(9_900, await SaldoAsync(ana));
        var saved = await NoBancoAsync(db => db.Auctions.SingleAsync(a => a.Id == leilao.Id, Ct));
        Assert.Equal(100, saved.CurrentBidAmount);
        Assert.Equal(ana.Id, saved.LeaderParticipantId);
        var entry = await NoBancoAsync(db => db.CreditEntries.SingleAsync(c => c.ParticipantId == ana.Id && c.Type == CreditEntryType.BidHold, Ct));
        Assert.Equal(-100, entry.Amount);
        Assert.Equal(leilao.Id, entry.AuctionId);
        var placed = await NoBancoAsync(db => db.Bids.SingleAsync(b => b.Id == bid.BidId, Ct));
        Assert.NotEqual(default, placed.PlacedAt);
    }

    [Fact]
    public async Task Lance_que_cobre_devolve_a_reserva_do_lider_anterior()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await DarLanceAsync(ana, leilao.Id, 100);

        var http = await DarLanceAsync(bia, leilao.Id, 110);

        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        Assert.Equal(10_000, await SaldoAsync(ana));
        Assert.Equal(9_890, await SaldoAsync(bia));
        var release = await NoBancoAsync(db => db.CreditEntries.SingleAsync(c => c.ParticipantId == ana.Id && c.Type == CreditEntryType.BidRelease, Ct));
        Assert.Equal(100, release.Amount);
    }

    [Fact]
    public async Task Lider_que_sobe_o_proprio_lance_reserva_so_a_diferenca()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await DarLanceAsync(ana, leilao.Id, 100);

        var http = await DarLanceAsync(ana, leilao.Id, 150);

        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        Assert.Equal(9_850, await SaldoAsync(ana));
    }

    [Fact]
    public async Task Repetir_o_lance_lider_devolve_o_mesmo_resultado_sem_reservar_de_novo()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var primeiro = await (await DarLanceAsync(ana, leilao.Id, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        var http = await DarLanceAsync(ana, leilao.Id, 100);

        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        Assert.Equal(primeiro!.BidId, (await http.Content.ReadFromJsonAsync<Bids.Response>(Ct))!.BidId);
        Assert.Equal(9_900, await SaldoAsync(ana));
        Assert.Equal(1, await NoBancoAsync(db => db.Bids.CountAsync(b => b.AuctionId == leilao.Id, Ct)));
    }

    [Fact]
    public async Task Lance_abaixo_do_minimo_devolve_409_com_o_minimo()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await DarLanceAsync(ana, leilao.Id, 100);

        var http = await DarLanceAsync(bia, leilao.Id, 105);

        Assert.Equal(HttpStatusCode.Conflict, http.StatusCode);
        Assert.Contains("110", await http.Content.ReadAsStringAsync(Ct));
        Assert.Equal(10_000, await SaldoAsync(bia));
    }

    [Fact]
    public async Task Saldo_insuficiente_devolve_400()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        var http = await DarLanceAsync(ana, leilao.Id, 10_001);

        Assert.Equal(HttpStatusCode.BadRequest, http.StatusCode);
        Assert.Equal(10_000, await SaldoAsync(ana));
    }

    [Fact]
    public async Task Mesmo_saldo_nao_lidera_dois_leiloes_que_so_poderia_pagar_uma_vez()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var (a, b) = (await CriarLeilaoAsync(dono), await CriarLeilaoAsync(dono));

        Assert.Equal(HttpStatusCode.Created, (await DarLanceAsync(ana, a.Id, 7_000)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await DarLanceAsync(ana, b.Id, 7_000)).StatusCode);
    }

    [Fact]
    public async Task Criador_nao_da_lance_no_proprio_leilao()
    {
        var dono = await NovoParticipanteAsync();
        var leilao = await CriarLeilaoAsync(dono);

        Assert.Equal(HttpStatusCode.Forbidden, (await DarLanceAsync(dono, leilao.Id, 100)).StatusCode);
    }

    [Fact]
    public async Task Leilao_inexistente_devolve_404()
    {
        var ana = await NovoParticipanteAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await DarLanceAsync(ana, Guid.NewGuid(), 100)).StatusCode);
    }

    [Fact]
    public async Task Sem_token_devolve_401()
    {
        var http = await factory.CreateClient().PostAsJsonAsync($"/api/auctions/{Guid.NewGuid()}/bids", new { amount = 100 }, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
    }

    [Fact]
    public async Task Leilao_com_prazo_vencido_devolve_409()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await NoBancoAsync(async db =>
        {
            await db.Auctions.Where(a => a.Id == leilao.Id)
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.EndsAt, DateTimeOffset.UtcNow.AddMinutes(-1)), Ct);
            return 0;
        });

        Assert.Equal(HttpStatusCode.Conflict, (await DarLanceAsync(ana, leilao.Id, 100)).StatusCode);
    }

    [Fact]
    public async Task Lance_dentro_da_janela_empurra_o_fim()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        // 1 minuto de leilão e janela de 120 s: qualquer lance já cai na janela.
        var leilao = await CriarLeilaoAsync(dono, duration: 1, window: 120, extension: 60);

        var bid = await (await DarLanceAsync(ana, leilao.Id, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        Assert.Equal(leilao.EndsAt.AddSeconds(60), bid!.EndsAt);
    }

    [Fact]
    public async Task Teto_de_prorrogacoes_para_de_empurrar_o_fim()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono, duration: 1, window: 120, extension: 60, maxExtensions: 1);

        var primeiro = await (await DarLanceAsync(ana, leilao.Id, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);
        var segundo = await (await DarLanceAsync(bia, leilao.Id, 110)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        Assert.Equal(leilao.EndsAt.AddSeconds(60), primeiro!.EndsAt);
        Assert.Equal(primeiro.EndsAt, segundo!.EndsAt); // teto atingido: o lance entra, mas o fim não anda
        var usadas = await NoBancoAsync(db => db.Auctions.Where(a => a.Id == leilao.Id).Select(a => a.ExtensionsUsed).SingleAsync(Ct));
        Assert.Equal(1, usadas);
    }

    [Fact]
    public async Task Lance_fora_da_janela_nao_muda_o_fim()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono, duration: 30, window: 30, extension: 30);

        var bid = await (await DarLanceAsync(ana, leilao.Id, 100)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        Assert.Equal(leilao.EndsAt, bid!.EndsAt);
    }

    [Fact]
    public async Task Lances_simultaneos_do_mesmo_valor_so_um_vence_e_o_saldo_fecha()
    {
        var dono = await NovoParticipanteAsync();
        var rivais = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => NovoParticipanteAsync()));
        var leilao = await CriarLeilaoAsync(dono);

        var respostas = await Task.WhenAll(rivais.Select(r => DarLanceAsync(r, leilao.Id, 100)));

        Assert.Equal(1, respostas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.All(respostas.Where(r => r.StatusCode != HttpStatusCode.Created), r => Assert.Equal(HttpStatusCode.Conflict, r.StatusCode));
        Assert.Equal(1, await NoBancoAsync(db => db.Bids.CountAsync(b => b.AuctionId == leilao.Id, Ct)));

        var saldos = await Task.WhenAll(rivais.Select(SaldoAsync));
        Assert.Equal(1, saldos.Count(s => s == 9_900));
        Assert.Equal(7, saldos.Count(s => s == 10_000));
    }

    [Fact]
    public async Task Teto_do_lider_cobre_lance_menor_e_o_rival_perde_na_hora()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await DarLanceAutomaticoAsync(ana, leilao.Id, 100, 200);

        var http = await DarLanceAsync(bia, leilao.Id, 110);

        var resposta = await http.Content.ReadFromJsonAsync<Bids.Response>(Ct);
        Assert.False(resposta!.IsLeader);
        Assert.Equal(120, resposta.CurrentAmount);
        var saved = await NoBancoAsync(db => db.Auctions.SingleAsync(a => a.Id == leilao.Id, Ct));
        Assert.Equal(120, saved.CurrentBidAmount);
        Assert.Equal(ana.Id, saved.LeaderParticipantId);
        Assert.Equal(9_800, await SaldoAsync(ana)); // continua reservando o teto
        Assert.Equal(10_000, await SaldoAsync(bia)); // não reservou nada: foi coberta na hora
        Assert.Equal(1, await NoBancoAsync(db => db.Bids.CountAsync(b => b.AuctionId == leilao.Id && b.IsAuto, Ct)));
    }

    [Fact]
    public async Task Lance_acima_do_teto_vence_e_devolve_o_teto_inteiro_do_rival()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await DarLanceAutomaticoAsync(ana, leilao.Id, 100, 200);

        var resposta = await (await DarLanceAutomaticoAsync(bia, leilao.Id, 150, 300)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        Assert.True(resposta!.IsLeader);
        Assert.Equal(210, resposta.CurrentAmount); // teto do rival mais um incremento
        Assert.Equal(10_000, await SaldoAsync(ana));
        Assert.Equal(9_700, await SaldoAsync(bia));
        var saved = await NoBancoAsync(db => db.Auctions.SingleAsync(a => a.Id == leilao.Id, Ct));
        Assert.Equal(bia.Id, saved.LeaderParticipantId);
        Assert.Equal(300, saved.LeaderMaxBid);
    }

    [Fact]
    public async Task Lance_sem_teto_acima_do_teto_do_rival_vence_pelo_valor_dado()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        await DarLanceAutomaticoAsync(ana, leilao.Id, 100, 105);

        var resposta = await (await DarLanceAsync(bia, leilao.Id, 110)).Content.ReadFromJsonAsync<Bids.Response>(Ct);

        Assert.True(resposta!.IsLeader);
        Assert.Equal(110, resposta.CurrentAmount);
        Assert.Equal(10_000, await SaldoAsync(ana));
    }

    [Fact]
    public async Task Teto_menor_que_o_lance_devolve_400()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        var http = await DarLanceAutomaticoAsync(ana, leilao.Id, 100, 90);

        Assert.Equal(HttpStatusCode.BadRequest, http.StatusCode);
    }

    [Fact]
    public async Task Saldo_precisa_cobrir_o_teto_e_nao_so_o_lance()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        var http = await DarLanceAutomaticoAsync(ana, leilao.Id, 100, 20_000);

        Assert.Equal(HttpStatusCode.BadRequest, http.StatusCode);
        Assert.Equal(10_000, await SaldoAsync(ana));
    }
}
