using ContasLocal.Application.Reports;

namespace ContasLocal.Api.Endpoints;

public static class ReportEndpoints
{
    public static RouteGroupBuilder MapReportEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/reports", async (
                CreateReportRequest request,
                IReportJobService reports,
                CancellationToken cancellationToken) =>
            {
                var job = await reports.CreateAsync(request.Month, request.Format, request.InstitutionBank, cancellationToken);
                return Results.Accepted($"/api/v1/reports/{job.Id}", job);
            })
            .WithName("CreateReportJob")
            .WithTags("Reports")
            .WithSummary("Agenda a geração de um relatório mensal e o exporta em segundo plano.");

        api.MapGet("/reports/{id:guid}", async (
                Guid id,
                IReportJobService reports,
                CancellationToken cancellationToken) =>
            {
                var job = await reports.FindAsync(id, cancellationToken);
                return job is null ? Results.NotFound() : Results.Ok(job);
            })
            .WithName("GetReportJob")
            .WithTags("Reports");

        api.MapGet("/reports/{id:guid}/download", async (
                Guid id,
                IReportJobService reports,
                CancellationToken cancellationToken) =>
            {
                var file = await reports.FindFileAsync(id, cancellationToken);
                return file is null
                    ? Results.NotFound()
                    : Results.File(file.Content, file.ContentType, file.FileName);
            })
            .WithName("DownloadReport")
            .WithTags("Reports");

        return api;
    }
}
