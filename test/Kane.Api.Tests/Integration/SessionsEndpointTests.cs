using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Database;
using Kane.Service.Features.Sessions.Start;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class SessionsEndpointTests(KaneApiFactory factory)
{
    [Fact]
    public async Task Post_sessions_cria_participante_com_saldo_inicial_e_devolve_token()
    {
        var client = factory.CreateClient();

        var http = await client.PostAsync("/api/sessions", null, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        var session = await http.Content.ReadFromJsonAsync<Response>(TestContext.Current.CancellationToken);
        Assert.NotNull(session);
        Assert.Equal(10_000, session.Credits);
        Assert.False(string.IsNullOrWhiteSpace(session.DisplayName));

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();
        var participant = await db.Participants.SingleAsync(p => p.Id == session.ParticipantId, TestContext.Current.CancellationToken);
        Assert.Equal(session.DisplayName, participant.DisplayName);
        var entry = await db.CreditEntries.SingleAsync(c => c.ParticipantId == session.ParticipantId, TestContext.Current.CancellationToken);
        Assert.Equal(10_000, entry.Amount);
        Assert.NotEqual(default, entry.CreatedAt);
    }

    [Fact]
    public async Task Rota_protegida_sem_token_devolve_401()
    {
        var http = await factory.CreateClient().GetAsync("/api/qualquer", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
    }

    [Fact]
    public async Task Sem_token_a_resposta_nao_explica_o_motivo()
    {
        var http = await factory.CreateClient().GetAsync("/api/auctions", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
        Assert.Contains("Você não tem permissão.", await http.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task Token_emitido_e_aceito_na_autenticacao()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, TestContext.Current.CancellationToken))
            .Content.ReadFromJsonAsync<Response>(TestContext.Current.CancellationToken);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);

        var http = await client.GetAsync("/api/qualquer", TestContext.Current.CancellationToken);

        // 404: passou pela autenticação, a rota é que não existe.
        Assert.Equal(HttpStatusCode.NotFound, http.StatusCode);
    }
}
