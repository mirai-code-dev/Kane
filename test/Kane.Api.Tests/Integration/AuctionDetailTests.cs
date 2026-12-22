using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Auctions = Kane.Service.Features.Auctions.Create;
using Detail = Kane.Service.Features.Auctions.Get;
using BidList = Kane.Service.Features.Bids.List;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class AuctionDetailTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<(HttpClient Client, Sessions.Response Session)> NovoAsync()
    {
        var client = factory.CreateClient();
        var session = (await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct))!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return (client, session);
    }

    private static async Task<Guid> CriarAsync(HttpClient client) =>
        (await (await client.PostAsJsonAsync("/api/auctions", new Auctions.Command("Detalhe", null, 100, 10, 30), Ct)).Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;

    [Fact]
    public async Task Ver_leilao_traz_criador_lider_e_contagem()
    {
        var (dono, donoSessao) = await NovoAsync();
        var (ana, anaSessao) = await NovoAsync();
        var id = await CriarAsync(dono);
        await ana.PostAsJsonAsync($"/api/auctions/{id}/bids", new { amount = 100 }, Ct);

        var detalhe = await ana.GetFromJsonAsync<Detail.Response>($"/api/auctions/{id}", Ct);

        Assert.Equal(donoSessao.DisplayName, detalhe!.CreatorDisplayName);
        Assert.Equal(anaSessao.DisplayName, detalhe.LeaderDisplayName);
        Assert.Equal(1, detalhe.BidCount);
        Assert.Equal(110, detalhe.NextMinimumBid);
    }

    [Fact]
    public async Task Ver_leilao_inexistente_devolve_404()
    {
        var (client, _) = await NovoAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/auctions/{Guid.NewGuid()}", Ct)).StatusCode);
    }

    [Fact]
    public async Task Listar_lances_devolve_do_mais_recente_para_o_mais_antigo_com_nome()
    {
        var (dono, _) = await NovoAsync();
        var (ana, anaSessao) = await NovoAsync();
        var (bia, biaSessao) = await NovoAsync();
        var id = await CriarAsync(dono);
        await ana.PostAsJsonAsync($"/api/auctions/{id}/bids", new { amount = 100 }, Ct);
        await bia.PostAsJsonAsync($"/api/auctions/{id}/bids", new { amount = 110 }, Ct);

        var lances = await ana.GetFromJsonAsync<List<BidList.BidItem>>($"/api/auctions/{id}/bids", Ct);

        Assert.Equal([110L, 100L], lances!.Select(l => l.Amount));
        Assert.Equal([biaSessao.DisplayName, anaSessao.DisplayName], lances!.Select(l => l.DisplayName));
    }

    [Fact]
    public async Task Sem_sessao_os_dois_devolvem_401()
    {
        var anonimo = factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/auctions/{Guid.NewGuid()}", Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync($"/api/auctions/{Guid.NewGuid()}/bids", Ct)).StatusCode);
    }
}
