namespace Kane.Database.Entities;

/// <summary>Entidade só de inserção (ex.: extrato): sem data de alteração.</summary>
public interface ICreatedAt
{
    DateTimeOffset CreatedAt { get; set; }
}
