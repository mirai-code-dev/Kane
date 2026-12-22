namespace Kane.Api.Authentication;

/// <summary>Nomes dos claims do token. Quem emite e quem lê (adapter) são os dois do Api, então o literal fica aqui.</summary>
internal static class AuthClaims
{
    public const string Subject = "sub";
    public const string Permission = "permission";
}
