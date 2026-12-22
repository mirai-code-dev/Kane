namespace Kane.Common.Constantes;

/// <summary>
/// Permissões que o Api/Worker colocam no contexto e que os Commands/Queries exigem via
/// <c>[RequirePermission]</c>. Vive no Common porque quem emite e quem confere precisam do mesmo literal.
/// </summary>
public static class Permissions
{
    public const string BidsPlace = "bids.place";

    /// <summary>O que toda sessão anônima de participante recebe no token.</summary>
    public static readonly string[] Participant = [BidsPlace];
}
