using Microsoft.EntityFrameworkCore;

namespace Kane.Database;

public partial class KaneDbContext
{
    // só registra: o mapeamento de cada entidade mora na sua Configuration
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KaneDbContext).Assembly);
    }
}
