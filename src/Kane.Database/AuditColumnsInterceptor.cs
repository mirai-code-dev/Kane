using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Kane.Database;

/// <summary>Preenche CreatedAt/UpdatedAt no único SaveChanges de cada Command (mesmo commit, um ponto só).</summary>
public sealed class AuditColumnsInterceptor(TimeProvider clock) : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return ValueTask.FromResult(result);
    }

    private void Apply(DbContext? context)
    {
        if (context is null) return;
        var now = clock.GetUtcNow();
        foreach (var entry in context.ChangeTracker.Entries<ICreatedAt>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
        }

        foreach (var entry in context.ChangeTracker.Entries<IAuditColumns>())
        {
            if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }
    }
}
