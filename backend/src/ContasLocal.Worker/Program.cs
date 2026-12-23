using ContasLocal.Application.Sync;
using ContasLocal.Infrastructure;
using ContasLocal.Infrastructure.Integrations;
using ContasLocal.Worker;

var builder = Host.CreateApplicationBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Finance")
    ?? throw new InvalidOperationException("A configuração ConnectionStrings:Finance é obrigatória.");
var pluggySettings = PluggySettings.FromConfiguration(builder.Configuration);

builder.Services.AddFinanceInfrastructure(connectionString, pluggySettings);
builder.Services.AddHostedService<SyncJobWorker>();

await builder.Build().RunAsync();
