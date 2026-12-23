using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ContasLocal.Infrastructure.Persistence;

public sealed class DesignTimeFinanceDbContextFactory : IDesignTimeDbContextFactory<FinanceDbContext>
{
    public FinanceDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Finance")
            ?? "Server=localhost,1433;Database=ContasLocal;Trusted_Connection=True;TrustServerCertificate=True;Encrypt=False";
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new FinanceDbContext(options);
    }
}
