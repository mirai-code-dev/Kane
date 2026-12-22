namespace Kane.Database.Entities;

public interface IAuditColumns : ICreatedAt
{
    DateTimeOffset? UpdatedAt { get; set; }
}
