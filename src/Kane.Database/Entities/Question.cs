namespace Kane.Database.Entities;

/// <summary>Pergunta de um participante ao criador do leilão. A resposta é uma só e pública.</summary>
public class Question : Entity
{
    public Guid AuctionId { get; set; }
    public Auction Auction { get; set; } = null!;
    public Guid AskerParticipantId { get; set; }
    public Participant Asker { get; set; } = null!;
    public required string Text { get; set; }
    public string? Answer { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? AnsweredAt { get; set; }
}
