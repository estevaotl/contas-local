using ContasLocal.Application.Invoices;
using ContasLocal.Application.Sync;
using ContasLocal.Infrastructure.Integrations;
using ContasLocal.Infrastructure.Invoices;
using ContasLocal.Infrastructure.Persistence;
using ContasLocal.Infrastructure.Sync;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace ContasLocal.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddFinanceInfrastructure(
        this IServiceCollection services,
        string connectionString,
        PluggySettings pluggySettings)
    {
        services.AddDbContextFactory<FinanceDbContext>(options => options
            .UseSqlServer(connectionString, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

        services.AddHttpClient<PluggyApiClient>(client =>
        {
            client.BaseAddress = new Uri("https://api.pluggy.ai/");
            client.Timeout = TimeSpan.FromSeconds(45);
        });

        services.AddSingleton(pluggySettings);
        services.AddScoped<IInvoiceQuery, InvoiceQueryRepository>();
        services.AddScoped<IInstallmentPurchaseQuery, InstallmentPurchaseQueryRepository>();
        services.AddScoped<ISyncJobRepository, SqlSyncJobRepository>();
        services.AddScoped<ISyncJobService, SyncJobService>();
        services.AddScoped<IPluggySyncRunner, PluggySyncRunner>();
        return services;
    }
}
