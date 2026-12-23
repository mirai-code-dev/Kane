using Kane.Api;
using Kane.Api.Adapters;
using Kane.Api.Authentication;
using Kane.Api.Docs;
using Kane.Api.Filters;
using Kane.Api.Hubs;
using Kane.Database;
using Kane.Service;
using Kane.Service.Infrastructure;
using Kane.Service.Services.Sessions;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseDefaultServiceProvider(o => { o.ValidateOnBuild = true; o.ValidateScopes = true; });

var connection = builder.Configuration.GetConnectionString("Kane")
    ?? (builder.Environment.IsDevelopment()
        ? DatabaseRegistration.LocalDevelopmentConnectionString
        : throw new InvalidOperationException("ConnectionStrings:Kane não configurada."));

builder.AddKaneDatabase(connection);
builder.AddKaneService(builder.Configuration.GetSection("Session").Get<SessionSettings>());
builder.AddKaneAuthentication();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAuthenticationContext, HttpAuthenticationContext>();
builder.Services.AddKaneRateLimiting(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddSingleton<AuctionPresence>();
builder.Services.AddSingleton<Microsoft.AspNetCore.SignalR.IUserIdProvider, SubUserIdProvider>();
builder.Services.AddHostedService<OutboxDispatcher>();
builder.Services.AddKaneDocs();

// O front pode morar em outra origem (Cloudflare Pages); sem a lista, nada de CORS e o proxy do front segue como único caminho.
var allowedOrigins = (builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? []).Where(o => !string.IsNullOrWhiteSpace(o)).ToArray();
if (allowedOrigins.Length > 0)
{
    // `Date` não é exposto por padrão e o front acerta o relógio do leilão por ele. Sem cookie: o token vai em header ou na query.
    builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("Date")));
}

// 401 e 403 dizem o mesmo para todo mundo: explicar qual regra barrou (sessão, criador, cargo) ensinaria as rotas a quem não devia saber.
builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    if (context.ProblemDetails.Status is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        context.ProblemDetails.Title = "Você não tem permissão.";
});
builder.Services.AddExceptionHandler<AppExceptionHandler>();

var app = builder.Build();

// O IP real do cliente (limite de requisições) só vale vindo de proxy conhecido; sem a lista configurada, o cabeçalho é ignorado.
if (app.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() is { Length: > 0 } networks)
{
    var forwarded = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto, ForwardLimit = 1 };
    forwarded.KnownIPNetworks.Clear();
    forwarded.KnownProxies.Clear();
    foreach (var network in networks)
        forwarded.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
    app.UseForwardedHeaders(forwarded);
}

// Antes do tratamento de erro e do limite: a resposta de erro e o 429 também precisam dos cabeçalhos, senão o navegador os mostra como falha de rede.
if (allowedOrigins.Length > 0)
    app.UseCors();

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok()).AllowAnonymous().ExcludeFromDescription();
app.MapControllers();
app.MapKaneDocs();
app.MapHub<AuctionsHub>(AuctionsHub.Path);

app.Run();

public partial class Program;
