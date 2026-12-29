using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ContasLocal.Infrastructure.Persistence;

public static class FinanceDatabaseInitializer
{
    public static async Task InitializeFinanceDatabaseAsync(
        this IServiceProvider services,
        bool seedDemoData,
        CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
        await db.Database.MigrateAsync(cancellationToken);
        await DemoDataSeeder.SeedAsync(db, seedDemoData, cancellationToken);
    }
}
