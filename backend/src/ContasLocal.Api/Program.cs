using ContasLocal.Api.Endpoints;
using ContasLocal.Infrastructure;
using ContasLocal.Infrastructure.Integrations;
using ContasLocal.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Finance")
    ?? throw new InvalidOperationException("A configuração ConnectionStrings:Finance é obrigatória.");
var pluggySettings = PluggySettings.FromConfiguration(builder.Configuration);

builder.Services.AddFinanceInfrastructure(connectionString, pluggySettings);
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddOpenApi();
builder.Services.AddCors(options => options.AddPolicy("local-frontend", policy => policy
    .WithOrigins(
        builder.Configuration["FRONTEND_ORIGIN"] ?? "http://localhost:5173",
        "http://127.0.0.1:5173",
        "http://localhost:8081",
        "http://127.0.0.1:8081")
    .AllowAnyHeader()
    .AllowAnyMethod()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseCors("local-frontend");

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

app.MapHealthEndpoints();

var api = app.MapGroup("/api/v1");
api.MapInstitutionEndpoints();
api.MapIntegrationEndpoints();
api.MapInvoiceEndpoints();
api.MapReportEndpoints();
api.MapSyncEndpoints();
api.MapTransactionEndpoints();

await app.Services.InitializeFinanceDatabaseAsync(
    builder.Configuration.GetValue<bool>("DEMO_DATA_ENABLED"));

app.Run();

public partial class Program;
