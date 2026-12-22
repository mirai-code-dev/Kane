namespace Kane.Database.Entities;

/// <summary>Operação já executada: a chave (derivada dos dados) e a resposta devolvida, para repetir a mesma resposta. Expurgada depois de ~8 dias.</summary>
public class IdempotencyRecord : ICreatedAt
{
    /// <summary>Chave derivada, não sequencial: é a PK de propósito (o índice único é o que barra a corrida).</summary>
    public Guid Key { get; set; }
    public required string Response { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
