using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Kane.Common.Pagination;
using Kane.Service.Features.Auctions.Search;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Kane.Database;
using Auctions = Kane.Service.Features.Auctions.Create;
using Sessions = Kane.Service.Features.Sessions.Start;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class AuctionsSearchTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    private async Task<HttpClient> ClientAsync() => (await SessionAsync()).Client;

    private async Task<(HttpClient Client, Guid ParticipantId)> SessionAsync()
    {
        var client = factory.CreateClient();
        var session = await (await client.PostAsync("/api/sessions", null, Ct)).Content.ReadFromJsonAsync<Sessions.Response>(Ct);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session!.Token);
        return (client, session.ParticipantId);
    }

    /// <summary>Cria N leilões com um marcador único no título, para cada teste filtrar só os seus no banco compartilhado.</summary>
    private static async Task<string> CriarLeiloesAsync(HttpClient client, int count)
    {
        var marker = "busca-" + Guid.NewGuid().ToString("N")[..8];
        for (var i = 1; i <= count; i++)
        {
            var http = await client.PostAsJsonAsync("/api/auctions", new Auctions.Command($"{marker} n{i}", null, 100, 10, 30), Ct);
            Assert.Equal(HttpStatusCode.Created, http.StatusCode);
        }
        return marker;
    }

    private static async Task<PagedResponse<AuctionSummary>> BuscarAsync(HttpClient client, string query)
    {
        var http = await client.GetAsync($"/api/auctions?{query}", Ct);
        Assert.Equal(HttpStatusCode.OK, http.StatusCode);
        return (await http.Content.ReadFromJsonAsync<PagedResponse<AuctionSummary>>(Ct))!;
    }

    [Fact]
    public async Task Sem_token_devolve_401()
    {
        var http = await factory.CreateClient().GetAsync("/api/auctions", Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
    }

    [Fact]
    public async Task Filtra_pelo_texto_e_ordena_do_mais_novo_para_o_mais_antigo()
    {
        var client = await ClientAsync();
        var marker = await CriarLeiloesAsync(client, 3);

        var result = await BuscarAsync(client, $"text={marker}");

        Assert.Equal(3, result.Pagination.TotalCount);
        Assert.Equal([$"{marker} n3", $"{marker} n2", $"{marker} n1"], result.Data.Select(a => a.Title));
    }

    [Fact]
    public async Task Pagina_com_metadados_e_sem_repetir_item_entre_paginas()
    {
        var client = await ClientAsync();
        var marker = await CriarLeiloesAsync(client, 5);

        var p1 = await BuscarAsync(client, $"text={marker}&page=1&pageSize=2");
        var p2 = await BuscarAsync(client, $"text={marker}&page=2&pageSize=2");
        var p3 = await BuscarAsync(client, $"text={marker}&page=3&pageSize=2");

        Assert.Equal(new PaginationMetadata(1, 2, 3, 5), p1.Pagination);
        Assert.Equal([2, 2, 1], [p1.Data.Count, p2.Data.Count, p3.Data.Count]);
        Assert.Equal(5, p1.Data.Concat(p2.Data).Concat(p3.Data).Select(a => a.Id).Distinct().Count());
    }

    [Fact]
    public async Task Pagina_alem_da_ultima_volta_vazia_com_o_total_real()
    {
        var client = await ClientAsync();
        var marker = await CriarLeiloesAsync(client, 2);

        var result = await BuscarAsync(client, $"text={marker}&page=9&pageSize=2");

        Assert.Empty(result.Data);
        Assert.Equal(new PaginationMetadata(9, 2, 1, 2), result.Pagination);
    }

    [Fact]
    public async Task Tamanho_de_pagina_acima_do_teto_vira_50_e_invalido_vira_20()
    {
        var client = await ClientAsync();

        Assert.Equal(50, (await BuscarAsync(client, "pageSize=500")).Pagination.PageSize);
        Assert.Equal(20, (await BuscarAsync(client, "pageSize=0")).Pagination.PageSize);
        Assert.Equal(1, (await BuscarAsync(client, "page=-3")).Pagination.CurrentPage);
    }

    [Fact]
    public async Task Filtra_por_status()
    {
        var client = await ClientAsync();
        var marker = await CriarLeiloesAsync(client, 2);
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<KaneDbContext>().Auctions.Where(a => a.Title == $"{marker} n1")
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, Kane.Common.Enums.AuctionStatus.Closed), Ct);
        }

        var abertos = await BuscarAsync(client, $"text={marker}&status=Open");
        var fechados = await BuscarAsync(client, $"text={marker}&status=Closed");

        Assert.Equal([$"{marker} n2"], abertos.Data.Select(a => a.Title));
        Assert.Equal([$"{marker} n1"], fechados.Data.Select(a => a.Title));
    }

    [Fact]
    public async Task Arrematados_sao_so_os_encerrados_que_o_proprio_participante_venceu()
    {
        var (client, meuId) = await SessionAsync();
        var marker = await CriarLeiloesAsync(client, 2);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();
            await db.Auctions.Where(a => a.Title.StartsWith(marker))
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, Kane.Common.Enums.AuctionStatus.Closed), Ct);
            await db.Auctions.Where(a => a.Title == $"{marker} n1")
                .ExecuteUpdateAsync(s => s.SetProperty(a => a.LeaderParticipantId, meuId), Ct);
        }

        var arrematados = await BuscarAsync(client, $"text={marker}&status=Won");
        var encerrados = await BuscarAsync(client, $"text={marker}&status=Closed");

        var outro = (await SessionAsync()).Client;
        var dosOutros = await BuscarAsync(outro, $"text={marker}&status=Won");

        Assert.Equal([$"{marker} n1"], arrematados.Data.Select(a => a.Title));
        Assert.Equal(2, encerrados.Data.Count);
        Assert.Empty(dosOutros.Data);
    }

    [Fact]
    public async Task Status_desconhecido_devolve_400()
    {
        var http = await (await ClientAsync()).GetAsync("/api/auctions?status=Talvez", Ct);

        Assert.Equal(HttpStatusCode.BadRequest, http.StatusCode);
    }

    [Fact]
    public async Task Resumo_traz_o_proximo_lance_minimo()
    {
        var client = await ClientAsync();
        var marker = await CriarLeiloesAsync(client, 1);

        var item = (await BuscarAsync(client, $"text={marker}")).Data.Single();

        Assert.Equal(100, item.NextMinimumBid);
        Assert.Null(item.CurrentBidAmount);
    }
}
