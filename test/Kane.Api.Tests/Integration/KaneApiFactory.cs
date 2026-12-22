using Kane.Database;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.MsSql;

namespace Kane.Api.Tests.Integration;

/// <summary>Sobe um SQL Server real (Testcontainers), aplica as migrations e hospeda o Api em memória.</summary>
public sealed class KaneApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Chave só de teste, com mais de 32 bytes.
    private const string SigningKey = "chave-de-teste-com-mais-de-32-bytes-0123456789";

    private readonly MsSqlContainer _sql = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    public async ValueTask InitializeAsync()
    {
        await _sql.StartAsync();
        // Migra ANTES de subir o host: acessar Services já inicia o dispatcher do outbox, que não pode olhar um banco sem tabelas.
        await using var db = new KaneDbContext(new DbContextOptionsBuilder<KaneDbContext>().UseSqlServer(_sql.GetConnectionString()).Options);
        await db.Database.MigrateAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Kane", _sql.GetConnectionString());
        builder.UseSetting("Jwt:SigningKey", SigningKey);
        builder.UseSetting("RateLimiting:RequestsPerMinute", "100000");
        builder.UseSetting("RateLimiting:SessionsPerMinute", "100000");
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _sql.DisposeAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<KaneApiFactory>
{
    public const string Name = "api";
}
