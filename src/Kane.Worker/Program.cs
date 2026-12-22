using Kane.Database;
using Kane.Infrastructure;
using Kane.Service;
using Kane.Service.Infrastructure;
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

builder.Services.AddScoped<IAuthenticationContext, SystemAuthenticationContext>();
// Os handlers de sessão vivem no mesmo assembly e o contêiner valida todos; quem emite token é o Api.
builder.Services.AddSingleton<ISessionTokenIssuer, ApiOnlySessionTokenIssuer>();
builder.Services.AddHostedService<AuctionClosingService>();
builder.Services.AddHostedService<MaintenanceService>();

builder.Build().Run();

namespace Kane.Worker
{
    internal sealed class ApiOnlySessionTokenIssuer : ISessionTokenIssuer
    {
        public string Issue(Guid participantId, DateTimeOffset expiresAt) =>
            throw new InvalidOperationException("Sessões são emitidas pelo Api, não pelo Worker.");
    }
}
