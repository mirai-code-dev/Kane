using System.Net;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class CorsTests(KaneApiFactory factory)
{
    public const string AllowedOrigin = "https://kane.exemplo.dev";

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/sessions");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type,x-signalr-user-agent");
        return request;
    }

    [Fact]
    public async Task Preflight_da_origem_permitida_e_aceito_com_os_cabecalhos_pedidos()
    {
        var http = await factory.CreateClient().SendAsync(Preflight(AllowedOrigin), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NoContent, http.StatusCode);
        Assert.Equal(AllowedOrigin, http.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("authorization", string.Join(",", http.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
        Assert.False(http.Headers.Contains("Access-Control-Allow-Credentials"));
    }

    [Fact]
    public async Task Preflight_de_outra_origem_nao_recebe_permissao()
    {
        var http = await factory.CreateClient().SendAsync(Preflight("https://intruso.example"), TestContext.Current.CancellationToken);

        Assert.False(http.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task Resposta_expoe_o_Date_para_o_front_acertar_o_relogio_do_leilao()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/health");
        request.Headers.Add("Origin", AllowedOrigin);

        var http = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(AllowedOrigin, http.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Contains("Date", string.Join(",", http.Headers.GetValues("Access-Control-Expose-Headers")), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Resposta_401_de_origem_permitida_tambem_leva_o_cabecalho()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/auctions");
        request.Headers.Add("Origin", AllowedOrigin);

        var http = await factory.CreateClient().SendAsync(request, TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, http.StatusCode);
        Assert.Equal(AllowedOrigin, http.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }
}
