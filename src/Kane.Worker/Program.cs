using Kane.Database;
using Kane.Infrastructure;
using Kane.Service;
using Kane.Service.Infrastructure;
using Kane.Service.Services.Bots;
using Kane.Service.Services.Sessions;
using Kane.Worker;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.Configure<HostOptions>(o => o.BackgroundServiceExceptionBehavior = BackgroundServiceExceptionBehavior.StopHost);

var connection = builder.Configuration.GetConnectionString("Kane")
    ?? (builder.Environment.IsDevelopment()
        ? DatabaseRegistration.LocalDevelopmentConnectionString
        : throw new InvalidOperationException("ConnectionStrings:Kane não configurada."));

builder.AddKaneDatabase(connection);
builder.AddKaneService(builder.Configuration.GetSection("Session").Get<SessionSettings>());

// O mesmo objeto atende a porta (IAuthenticationContext) e o runner, que o usa para "jogar como" um bot.
builder.Services.AddScoped<SystemAuthenticationContext>();
builder.Services.AddScoped<IAuthenticationContext>(sp => sp.GetRequiredService<SystemAuthenticationContext>());
// Os handlers de sessão vivem no mesmo assembly e o contêiner valida todos; quem emite token é o Api.
builder.Services.AddSingleton<ISessionTokenIssuer, ApiOnlySessionTokenIssuer>();
builder.Services.AddHostedService<AuctionClosingService>();
builder.Services.AddHostedService<MaintenanceService>();

var bots = builder.Configuration.GetSection("Bots").Get<BotSettings>() ?? new BotSettings();
bots.EnsureValid();
builder.Services.AddSingleton(bots);
builder.Services.AddSingleton<BotStrategy>();
builder.Services.AddSingleton<BotRunner>();
if (bots.Enabled)
    builder.Services.AddHostedService<BotService>();

builder.Build().Run();

namespace Kane.Worker
{
    internal sealed class ApiOnlySessionTokenIssuer : ISessionTokenIssuer
    {
        public string Issue(Guid participantId, DateTimeOffset expiresAt) =>
            throw new InvalidOperationException("Sessões são emitidas pelo Api, não pelo Worker.");
    }
}
