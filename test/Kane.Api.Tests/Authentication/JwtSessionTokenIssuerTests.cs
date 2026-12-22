using System.Text;
using Kane.Api.Authentication;
using Kane.Common.Constantes;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Kane.Api.Tests.Authentication;

public class JwtSessionTokenIssuerTests
{
    private static readonly JwtSettings Settings = new();
    private static readonly SymmetricSecurityKey Key = new(Encoding.UTF8.GetBytes("uma-chave-de-teste-com-mais-de-32-bytes!!"));

    private static TokenValidationParameters Parameters(SecurityKey key) => new()
    {
        ValidIssuer = Settings.Issuer,
        ValidAudience = Settings.Audience,
        IssuerSigningKey = key,
        ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
        ClockSkew = TimeSpan.Zero,
    };

    [Fact]
    public async Task Token_carries_participant_id_and_permissions_and_expires_with_the_session()
    {
        var id = Guid.NewGuid();
        var expiresAt = DateTimeOffset.UtcNow.AddHours(24);

        var token = new JwtSessionTokenIssuer(Settings, Key).Issue(id, expiresAt);
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(Key));

        Assert.True(result.IsValid);
        var jwt = (JsonWebToken)result.SecurityToken;
        Assert.Equal(id.ToString(), jwt.Subject);
        Assert.Equal(Permissions.Participant, jwt.Claims.Where(c => c.Type == "permission").Select(c => c.Value));
        Assert.True(Math.Abs((jwt.ValidTo - expiresAt.UtcDateTime).TotalSeconds) < 2);
    }

    [Fact]
    public async Task Token_signed_with_another_key_is_rejected()
    {
        var token = new JwtSessionTokenIssuer(Settings, Key).Issue(Guid.NewGuid(), DateTimeOffset.UtcNow.AddHours(1));
        var otherKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("outra-chave-de-teste-com-mais-de-32-bytes!"));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(otherKey));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task Expired_token_is_rejected()
    {
        var token = new JwtSessionTokenIssuer(Settings, Key).Issue(Guid.NewGuid(), DateTimeOffset.UtcNow.AddSeconds(-5));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(Key));

        Assert.False(result.IsValid);
    }
}
