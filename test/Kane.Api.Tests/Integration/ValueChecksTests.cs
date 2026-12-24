using System.Net.Http.Json;
using Kane.Common.Constantes;
using Kane.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Kane.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
public sealed class ValueChecksTests(KaneApiFactory factory)
{
    private static readonly CancellationToken Ct = TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("StartingPrice", Creditos.ValorMaximo + 1)]
    [InlineData("StartingPrice", 0)]
    [InlineData("MinIncrement", long.MaxValue)]
    [InlineData("MinIncrement", 0)]
    public async Task Banco_recusa_preco_e_incremento_fora_da_faixa(string coluna, long valor)
    {
        var client = factory.CreateClient();
        await client.PostAsync("/api/sessions", null, Ct);
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KaneDbContext>();
        var participante = await db.Participants.Select(p => p.Id).FirstAsync(Ct);

        var sql = $"""
            INSERT INTO Auctions (Id, Title, Category, Condition, StartingPrice, MinIncrement, EndsAt, CreatorParticipantId, Status,
                AntiSnipingWindowSeconds, AntiSnipingExtensionSeconds, MaxExtensions, ExtensionsUsed, CreatedAt)
            VALUES (NEWID(), 'x', 'other', 'good', {(coluna == "StartingPrice" ? valor : 100)}, {(coluna == "MinIncrement" ? valor : 10)},
                SYSDATETIMEOFFSET(), '{participante}', 'open', 0, 0, 0, 0, SYSDATETIMEOFFSET())
            """;

        var ex = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => db.Database.ExecuteSqlRawAsync(sql, Ct));
        Assert.Contains($"CK_Auctions_{coluna}", ex.Message);
    }
}
