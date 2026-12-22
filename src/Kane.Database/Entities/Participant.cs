namespace Kane.Database.Entities;

/// <summary>Sessão anônima de demonstração: nome gerado e saldo fictício. Expira e é limpa pelo Worker.</summary>
public class Participant : Entity, IAuditColumns
{
    public required string DisplayName { get; set; }
    /// <summary>Créditos livres (o que está reservado em lances líderes já saiu daqui).</summary>
    public long AvailableCredits { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    /// <summary>Participante do Worker que dá vida à demonstração. Não expira com a sessão e é recarregado quando o saldo baixa.</summary>
    public bool IsBot { get; set; }
    /// <summary>Concorrência otimista: saldo é check-then-act, dois lances simultâneos não podem gastar o mesmo crédito.</summary>
    public byte[] RowVersion { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }

    public List<CreditEntry> CreditEntries { get; set; } = [];
}
