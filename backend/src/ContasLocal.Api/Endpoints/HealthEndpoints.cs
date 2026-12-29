using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/health/live", () => Results.Ok(new { status = "healthy" }))
            .WithName("Liveness")
            .WithTags("Health");

        endpoints.MapGet("/health/ready", async (
                IDbContextFactory<FinanceDbContext> contextFactory,
                CancellationToken cancellationToken) =>
            {
                await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
                return await db.Database.CanConnectAsync(cancellationToken)
                    ? Results.Ok(new { status = "ready" })
                    : Results.Problem("O banco de dados está indisponível.", statusCode: StatusCodes.Status503ServiceUnavailable);
            })
            .WithName("Readiness")
            .WithTags("Health");

        return endpoints;
    }
}
