using System.Threading.RateLimiting;
using Kane.Api.Authentication;

namespace Kane.Api;

public static class RateLimiting
{
    public const string SessionsPolicy = "sessions";

    /// <summary>
    /// Limite geral por participante (ou por IP, sem sessão) e um bem mais duro para criar sessão, que é público e grava no banco.
    /// Atrás de proxy, o IP real só vale com ForwardedHeaders configurado para proxies conhecidos (ao hospedar).
    /// </summary>
    public static IServiceCollection AddKaneRateLimiting(this IServiceCollection services, IConfiguration configuration)
    {
        // Configuráveis só para os testes de integração não esbarrarem no limite; o padrão é o valor real.
        var perMinute = configuration.GetValue("RateLimiting:RequestsPerMinute", 120);
        var sessionsPerMinute = configuration.GetValue("RateLimiting:SessionsPerMinute", 10);

        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.User.FindFirst(AuthClaims.Subject)?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1) }));

            options.AddPolicy(SessionsPolicy, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = sessionsPerMinute, Window = TimeSpan.FromMinutes(1) }));
        });
    }
}
