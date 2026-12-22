namespace Kane.Api.Authentication;

/// <summary>Emissor e leitor são ambos do Api, por isso o literal fica aqui.</summary>
internal static class AuthClaims
{
    public const string Subject = "sub";
    public const string Role = "role";
}
