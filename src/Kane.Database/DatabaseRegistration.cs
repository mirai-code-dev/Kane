using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Kane.Database;

public static class DatabaseRegistration
{
    /// <summary>SQL Server de desenvolvimento em contêiner local. Nunca é usado fora do ambiente Development.</summary>
    public const string LocalDevelopmentConnectionString =
        "Server=127.0.0.1,1433;Database=Kane;User Id=sa;Password=Dev-Passw0rd-1;TrustServerCertificate=True";

    /// <summary>Única chamada que o host faz para ter o banco: entidade nova = arquivo novo, nada aqui muda.</summary>
    public static TBuilder AddKaneDatabase<TBuilder>(this TBuilder builder, string connectionString)
        where TBuilder : IHostApplicationBuilder
    {
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<AuditColumnsInterceptor>();
        builder.Services.AddDbContext<KaneDbContext>((sp, options) => options
            .UseSqlServer(connectionString, sql => sql.CommandTimeout(30))
            .AddInterceptors(sp.GetRequiredService<AuditColumnsInterceptor>()));
        return builder;
    }
}
