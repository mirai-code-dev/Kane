namespace Kane.Common.Constantes;

/// <summary>
/// Cargos que o Api/Worker colocam no contexto e que os Commands/Queries exigem via <c>[RequireRole]</c>.
/// Vive no Common porque quem emite e quem confere precisam do mesmo literal.
/// </summary>
public static class Roles
{
    /// <summary>Toda sessão anônima: cria leilões e dá lances.</summary>
    public const string Participant = "participant";

    /// <summary>Worker e bot: contexto de sistema, sem sessão de participante.</summary>
    public const string System = "system";
}
