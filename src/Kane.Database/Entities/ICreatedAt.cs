namespace Kane.Database.Entities;

/// <summary>Entidade só de inserção (ex.: extrato): tem data de criação, preenchida sozinha no SaveChanges, e nenhuma de alteração.</summary>
public interface ICreatedAt
{
    DateTimeOffset CreatedAt { get; set; }
}
