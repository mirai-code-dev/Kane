namespace Kane.Api.Authentication;

public sealed class JwtSettings
{
    public string Issuer { get; init; } = "kane";
    public string Audience { get; init; } = "kane-api";

    /// <summary>Chave de assinatura HS256 (mínimo 32 bytes). Nunca no repositório: variável de ambiente ou user-secrets.</summary>
    public string? SigningKey { get; init; }
}
