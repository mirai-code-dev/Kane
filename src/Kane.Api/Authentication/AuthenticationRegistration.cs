using System.Security.Cryptography;
using System.Text;
using Kane.Api.Hubs;
using Kane.Service.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;

namespace Kane.Api.Authentication;

public static class AuthenticationRegistration
{
    private const int MinimumKeyLength = 32;

    /// <summary>JWT Bearer com algoritmo FIXO (HS256) e negação por padrão: toda rota exige usuário autenticado, a exceção é <c>[AllowAnonymous]</c>.</summary>
    public static TBuilder AddKaneAuthentication<TBuilder>(this TBuilder builder)
        where TBuilder : IHostApplicationBuilder
    {
        var settings = builder.Configuration.GetSection("Jwt").Get<JwtSettings>() ?? new JwtSettings();

        var signingKey = settings.SigningKey;
        if (string.IsNullOrWhiteSpace(signingKey))
        {
            // Em desenvolvimento a chave é aleatória a cada start: os tokens antigos deixam de valer, e não há segredo para vazar.
            signingKey = builder.Environment.IsDevelopment()
                ? Convert.ToBase64String(RandomNumberGenerator.GetBytes(48))
                : throw new InvalidOperationException("Jwt:SigningKey não configurada.");
        }

        if (Encoding.UTF8.GetByteCount(signingKey) < MinimumKeyLength)
            throw new InvalidOperationException($"Jwt:SigningKey precisa de pelo menos {MinimumKeyLength} bytes.");

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey));

        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton<ISessionTokenIssuer>(new JwtSessionTokenIssuer(settings, key));

        builder.Services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.MapInboundClaims = false;
                // O navegador não manda Authorization no WebSocket: o token vai na query, só para o hub. Cuidado ao hospedar:
                // a URL com o token não pode ir para log de acesso (aqui o log de requisição do ASP.NET fica em Warning; proxy reverso e CDN precisam mascarar a query).
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        if (context.Request.Path.StartsWithSegments(AuctionsHub.Path) && context.Request.Query["access_token"] is { Count: > 0 } token)
                            context.Token = token;
                        return Task.CompletedTask;
                    },
                };
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = settings.Issuer,
                    ValidateAudience = true,
                    ValidAudience = settings.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = key,
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        builder.Services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        return builder;
    }
}
