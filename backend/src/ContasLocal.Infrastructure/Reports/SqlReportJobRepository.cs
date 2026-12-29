using ContasLocal.Application.Reports;
using ContasLocal.Domain.Entities;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Reports;

public sealed class SqlReportJobRepository(IDbContextFactory<FinanceDbContext> contextFactory) : IReportJobRepository
{
    public async Task<ReportJobDto> CreateAsync(string month, string format, string? institutionBank, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = new ReportJob { Month = month, Format = format, InstitutionBank = institutionBank };
        db.ReportJobs.Add(job);
        await db.SaveChangesAsync(cancellationToken);
        return ToDto(job);
    }

    public async Task<ReportJobDto?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.ReportJobs.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.PublicId == id, cancellationToken);
        return job is null ? null : ToDto(job);
    }

    public async Task<ReportFile?> FindFileAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.ReportJobs.AsNoTracking()
            .Where(candidate => candidate.PublicId == id && candidate.Status == ReportJobStatus.Succeeded)
            .Select(candidate => new { candidate.FileName, candidate.ContentType, candidate.Content })
            .SingleOrDefaultAsync(cancellationToken);
        return job?.Content is null || job.FileName is null || job.ContentType is null
            ? null
            : new ReportFile(job.FileName, job.ContentType, job.Content);
    }

    public async Task<ReportJobDto?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        await using var strategyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var strategy = strategyContext.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async () =>
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var job = await db.ReportJobs.FromSqlInterpolated($"""
                SELECT TOP (1) *
                FROM [finance].[ReportJobs] WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE ([Status] = {(int)ReportJobStatus.Pending} AND [AvailableAtUtc] <= {now})
                   OR ([Status] = {(int)ReportJobStatus.Processing} AND [LockedUntilUtc] <= {now})
                ORDER BY [CreatedAtUtc], [Id]
                """).SingleOrDefaultAsync(cancellationToken);

            if (job is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            job.MarkStarted(now, TimeSpan.FromMinutes(10));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ToDto(job);
        });
    }

    public async Task MarkSucceededAsync(Guid id, ReportExportResult result, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.ReportJobs.SingleOrDefaultAsync(candidate => candidate.PublicId == id, cancellationToken);
        if (job is null)
            return;
        job.MarkSucceeded(DateTimeOffset.UtcNow, result.FileName, result.ContentType, result.Content);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RetryOrFailAsync(Guid id, string error, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.ReportJobs.SingleOrDefaultAsync(candidate => candidate.PublicId == id, cancellationToken);
        if (job is null)
            return false;
        var retryScheduled = job.RetryOrFail(DateTimeOffset.UtcNow, error);
        await db.SaveChangesAsync(cancellationToken);
        return retryScheduled;
    }

    private static ReportJobDto ToDto(ReportJob job) =>
        new(job.PublicId, job.Month, job.Format, job.InstitutionBank, job.Status.ToString(), job.CreatedAtUtc, job.CompletedAtUtc, job.LastError, job.FileName);
}
