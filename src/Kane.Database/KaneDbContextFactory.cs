using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Kane.Database;

/// <summary>Só para o dotnet ef (design-time). Conexão da variável KANE_CONNECTION ou do SQL Server local de desenvolvimento.</summary>
public class KaneDbContextFactory : IDesignTimeDbContextFactory<KaneDbContext>
{
    public KaneDbContext CreateDbContext(string[] args)
    {
        var connection = Environment.GetEnvironmentVariable("KANE_CONNECTION")
            ?? "Server=localhost,1433;Database=Kane;User Id=sa;Password=Dev-Passw0rd-1;TrustServerCertificate=True";
        var options = new DbContextOptionsBuilder<KaneDbContext>().UseSqlServer(connection).Options;
        return new KaneDbContext(options);
    }
}
