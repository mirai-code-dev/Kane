using Kane.Database.Entities;
using Microsoft.EntityFrameworkCore;

namespace Kane.Database;

public partial class KaneDbContext
{
    // só registra: o mapeamento de cada entidade mora na sua Configuration
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(KaneDbContext).Assembly);

        // O Id vem do código (Entity). Dizer ao EF que o banco não gera evita que uma entidade nova, com Id já preenchido e
        // adicionada pela navegação de um pai rastreado, seja tratada como linha existente (UPDATE em vez de INSERT).
        foreach (var entity in modelBuilder.Model.GetEntityTypes().Where(e => typeof(Entity).IsAssignableFrom(e.ClrType)))
            modelBuilder.Entity(entity.ClrType).Property(nameof(Entity.Id)).ValueGeneratedNever();
    }
}
