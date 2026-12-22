using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Database;
using Kane.Service.Features.Auctions.Create;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class AuctionsEndpointTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;
    private static readonly Command Valid = new("  Relógio antigo  ", "Funciona", 100, 10, 30);

    private async Task<HttpClient> ClientComSessaoAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return client;
    }

    [Fact]
    public async Task Sem_token_devolve_401()
    {
        var http = await factory.CreateClient().PostAsJsonAsync("/api/auctions", Valid, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
    }

    [Fact]
    public async Task Participante_cria_leilao_aberto_com_fim_pelo_relogio_do_servidor()
    {
        var client = await ClientComSessaoAsync();
        var antes = DateTimeOffset.UtcNow;

        var http = await client.PostAsJsonAsync("/api/auctions", Valid, Ct);

        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        var auction = await http.Content.ReadFromJsonAsync<Response>(Ct);
        Assert.NotNull(auction);
        Assert.Equal("Relógio antigo", auction.Title);
        Assert.Equal("Open", auction.Status);
        Assert.InRange(auction.EndsAt, antes.AddMinutes(30), DateTimeOffset.UtcNow.AddMinutes(30));

        using var scope = factory.Services.CreateScope();
        var saved = await scope.ServiceProvider.GetRequiredService<KaneDbContext>().Auctions.SingleAsync(a => a.Id == auction.Id, Ct);
        Assert.Equal(100, saved.StartingPrice);
        Assert.Null(saved.CurrentBidAmount);
        Assert.NotEqual(default, saved.CreatedAt);
    }

    [Fact]
    public async Task Entrada_invalida_devolve_400_sem_gravar()
    {
        var client = await ClientComSessaoAsync();

        var http = await client.PostAsJsonAsync("/api/auctions", Valid with { Title = "", DurationMinutes = 0 }, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, http.StatusCode);
        var body = await http.Content.ReadAsStringAsync(Ct);
        Assert.Contains("Title", body);
        Assert.Contains("DurationMinutes", body);
    }
}
