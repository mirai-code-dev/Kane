namespace Kane.Database.Entities;

/// <summary>
/// Evento gravado na MESMA transação da mudança que o causou (outbox transacional). Quem publica é um dispatcher à parte,
/// então o evento nunca sai sem o dado ter sido gravado, e o dado gravado nunca fica sem o evento.
/// </summary>
public class OutboxMessage : ICreatedAt
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    /// <summary>Nome do tipo do evento (ex.: BidPlacedEvent): o dispatcher escolhe a entrega por ele.</summary>
    public required string Type { get; set; }
    public required string Payload { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? ProcessedAt { get; set; }
    /// <summary>Tentativas de entrega que falharam; passou do limite, o dispatcher para de insistir.</summary>
    public int Attempts { get; set; }
}
