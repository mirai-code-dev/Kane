namespace Kane.Database.Entities;

/// <summary>Gravado na MESMA transação da mudança que o causou (outbox transacional): o evento nunca sai sem o dado, nem o dado fica sem o evento.</summary>
public class OutboxMessage : Entity, ICreatedAt
{
    /// <summary>O dispatcher escolhe a entrega por este nome (ex.: BidPlacedEvent).</summary>
    public required string Type { get; set; }
    public required string Payload { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    /// <summary>Tentativas de entrega que falharam; passou do limite, o dispatcher para de insistir.</summary>
    public int Attempts { get; set; }
}
