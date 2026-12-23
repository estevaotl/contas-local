using ContasLocal.Application.Invoices;
using ContasLocal.Application.Sync;
using ContasLocal.Infrastructure;
using ContasLocal.Infrastructure.Integrations;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

app.MapGet("/health/live", () => Results.Ok(new { status = "healthy" }))
    .WithName("Liveness")
    .WithTags("Health");

app.MapGet("/health/ready", async (IDbContextFactory<FinanceDbContext> contextFactory, CancellationToken cancellationToken) =>
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "ready" })
            : Results.Problem("O banco de dados está indisponível.", statusCode: StatusCodes.Status503ServiceUnavailable);
    })
    .WithName("Readiness")
    .WithTags("Health");

var api = app.MapGroup("/api/v1");

api.MapGet("/integrations/pluggy/status", (PluggySettings settings) => Results.Ok(new
    {
        configured = settings.IsConfigured,
        credentialConfigured = !string.IsNullOrWhiteSpace(settings.ClientId) && !string.IsNullOrWhiteSpace(settings.ClientSecret),
        connections = settings.Connections.Count,
        maxConnections = settings.MaxConnections,
        error = settings.ConfigurationError
    }))
    .WithName("GetPluggyStatus")
    .WithTags("Integrations");

api.MapGet("/invoices", async (
        [FromQuery] string month,
        [FromQuery] int? accountId,
        IInvoiceQuery invoices,
        CancellationToken cancellationToken) =>
        Results.Ok(await invoices.GetMonthAsync(month, accountId, cancellationToken)))
    .WithName("GetInvoicesByMonth")
    .WithTags("Invoices")
    .WithSummary("Retorna faturas e lançamentos de cartão de um mês.");

api.MapGet("/installment-purchases", async (
        IInstallmentPurchaseQuery installments,
        CancellationToken cancellationToken) =>
        Results.Ok(await installments.GetAllAsync(cancellationToken)))
    .WithName("GetInstallmentPurchases")
    .WithTags("Invoices")
    .WithSummary("Retorna compras parceladas com progresso e saldo estimado.");

api.MapPost("/sync-jobs", async (
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        ISyncJobService syncJobs,
        PluggySettings settings,
        CancellationToken cancellationToken) =>
    {
        if (!settings.IsConfigured)
            return Results.Problem(settings.ConfigurationError, statusCode: StatusCodes.Status503ServiceUnavailable);

        var result = await syncJobs.EnqueueAsync(idempotencyKey ?? string.Empty, cancellationToken);
        return Results.Accepted($"/api/v1/sync-jobs/{result.Job.Id}", result.Job);
    })
    .WithName("CreateSyncJob")
    .WithTags("Sync")
    .WithSummary("Agenda uma sincronização Pluggy durável e idempotente.");

api.MapGet("/sync-jobs/{id:guid}", async (Guid id, ISyncJobService syncJobs, CancellationToken cancellationToken) =>
    {
        var job = await syncJobs.FindAsync(id, cancellationToken);
        return job is null ? Results.NotFound() : Results.Ok(job);
    })
    .WithName("GetSyncJob")
    .WithTags("Sync");

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();

public partial class Program;
