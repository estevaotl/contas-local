using ContasLocal.Application.Sync;
using ContasLocal.Infrastructure.Integrations;
using Microsoft.AspNetCore.Mvc;

namespace ContasLocal.Api.Endpoints;

public static class SyncEndpoints
{
    public static RouteGroupBuilder MapSyncEndpoints(this RouteGroupBuilder api)
    {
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

        api.MapGet("/sync-jobs/{id:guid}", async (
                Guid id,
                ISyncJobService syncJobs,
                CancellationToken cancellationToken) =>
            {
                var job = await syncJobs.FindAsync(id, cancellationToken);
                return job is null ? Results.NotFound() : Results.Ok(job);
            })
            .WithName("GetSyncJob")
            .WithTags("Sync");

        return api;
    }
}
