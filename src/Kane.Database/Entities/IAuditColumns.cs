namespace Kane.Database.Entities;

/// <summary>Preenchida sozinha no SaveChanges (AuditColumnsInterceptor); o handler nunca toca nestas datas.</summary>
public interface IAuditColumns
{
    DateTimeOffset CreatedAt { get; set; }
    DateTimeOffset? UpdatedAt { get; set; }
}
