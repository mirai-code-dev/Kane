using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace Kane.Database;

public static class DatabaseRegistration
{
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
