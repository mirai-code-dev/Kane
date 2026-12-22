using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Service.Features.Questions.List;
using Auctions = Kane.Service.Features.Auctions.Create;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class QuestionsEndpointTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<HttpClient> NovoParticipanteAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return client;
    }

    private static async Task<Guid> CriarLeilaoAsync(HttpClient owner)
    {
        var http = await owner.PostAsJsonAsync("/api/auctions", new Auctions.Command("Leilão de teste", null, 100, 10, 30), Ct);
        return (await http.Content.ReadFromJsonAsync<Auctions.Response>(Ct))!.Id;
    }

    private static Task<HttpResponseMessage> PerguntarAsync(HttpClient client, Guid auctionId, string text = "Funciona?") =>
        client.PostAsJsonAsync($"/api/auctions/{auctionId}/questions", new { text }, Ct);

    private static async Task<Guid> IdDaPerguntaAsync(HttpResponseMessage http) =>
        (await http.Content.ReadFromJsonAsync<Kane.Service.Features.Questions.Ask.Response>(Ct))!.Id;

    private static Task<HttpResponseMessage> ResponderAsync(HttpClient client, Guid auctionId, Guid questionId, string text = "Funciona.") =>
        client.PostAsJsonAsync($"/api/auctions/{auctionId}/questions/{questionId}/answer", new { text }, Ct);

    [Fact]
    public async Task Pergunta_aparece_na_lista_e_ganha_resposta_do_criador()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var http = await PerguntarAsync(ana, leilao);
        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        var id = await IdDaPerguntaAsync(http);

        var resposta = await ResponderAsync(dono, leilao, id, "Sim, funciona.");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        var lista = await ana.GetFromJsonAsync<List<QuestionItem>>($"/api/auctions/{leilao}/questions", Ct);
        var item = Assert.Single(lista!);
        Assert.Equal("Funciona?", item.Text);
        Assert.Equal("Sim, funciona.", item.Answer);
        Assert.NotNull(item.AnsweredAt);
    }

    [Fact]
    public async Task Criador_nao_pergunta_no_proprio_leilao()
    {
        var dono = await NovoParticipanteAsync();
        var leilao = await CriarLeilaoAsync(dono);

        var http = await PerguntarAsync(dono, leilao);

        Assert.Equal(HttpStatusCode.Forbidden, http.StatusCode);
        Assert.Contains("Você não tem permissão.", await http.Content.ReadAsStringAsync(Ct)); // sem dizer qual regra barrou
    }

    [Fact]
    public async Task So_o_criador_responde()
    {
        var (dono, ana, bia) = (await NovoParticipanteAsync(), await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var id = await IdDaPerguntaAsync(await PerguntarAsync(ana, leilao));

        Assert.Equal(HttpStatusCode.Forbidden, (await ResponderAsync(bia, leilao, id)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await ResponderAsync(ana, leilao, id)).StatusCode);
    }

    [Fact]
    public async Task Responder_duas_vezes_devolve_409()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        var id = await IdDaPerguntaAsync(await PerguntarAsync(ana, leilao));
        await ResponderAsync(dono, leilao, id);

        Assert.Equal(HttpStatusCode.Conflict, (await ResponderAsync(dono, leilao, id)).StatusCode);
    }

    [Fact]
    public async Task Terceira_pergunta_sem_resposta_passa_e_a_quarta_espera()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);
        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.Created, (await PerguntarAsync(ana, leilao, $"Pergunta {i}")).StatusCode);

        Assert.Equal(HttpStatusCode.Conflict, (await PerguntarAsync(ana, leilao, "Pergunta 4")).StatusCode);
    }

    [Fact]
    public async Task Texto_vazio_ou_longo_demais_devolve_400()
    {
        var (dono, ana) = (await NovoParticipanteAsync(), await NovoParticipanteAsync());
        var leilao = await CriarLeilaoAsync(dono);

        Assert.Equal(HttpStatusCode.BadRequest, (await PerguntarAsync(ana, leilao, "")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await PerguntarAsync(ana, leilao, new string('x', 301))).StatusCode);
    }

    [Fact]
    public async Task Leilao_inexistente_devolve_404()
    {
        var ana = await NovoParticipanteAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await PerguntarAsync(ana, Guid.NewGuid())).StatusCode);
    }
}
