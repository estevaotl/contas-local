using ContasLocal.Application.Sync;
using ContasLocal.Domain.Entities;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Sync;

public sealed class SqlSyncJobRepository(IDbContextFactory<FinanceDbContext> contextFactory) : ISyncJobRepository
{
    public async Task<EnqueueSyncResult> EnqueueAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var existing = await db.SyncJobs.AsNoTracking().SingleOrDefaultAsync(
            job => job.IdempotencyKey == idempotencyKey, cancellationToken);
        if (existing is not null)
            return new EnqueueSyncResult(ToDto(existing), false);

        var job = new SyncJob { IdempotencyKey = idempotencyKey };
        db.SyncJobs.Add(job);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new EnqueueSyncResult(ToDto(job), true);
        }
        catch (DbUpdateException)
        {
            await using var retryContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            var winner = await retryContext.SyncJobs.AsNoTracking().SingleOrDefaultAsync(
                candidate => candidate.IdempotencyKey == idempotencyKey, cancellationToken);
            if (winner is null)
                throw;
            return new EnqueueSyncResult(ToDto(winner), false);
        }
    }

    public async Task<SyncJobDto?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.SyncJobs.AsNoTracking().SingleOrDefaultAsync(candidate => candidate.PublicId == id, cancellationToken);
        return job is null ? null : ToDto(job);
    }

    public async Task<SyncJobDto?> ClaimNextAsync(CancellationToken cancellationToken)
    {
        await using var strategyContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var strategy = strategyContext.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async () =>
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
            var now = DateTimeOffset.UtcNow;
            var job = await db.SyncJobs.FromSqlInterpolated($"""
                SELECT TOP (1) *
                FROM [finance].[SyncJobs] WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE ([Status] = {(int)SyncJobStatus.Pending} AND [AvailableAtUtc] <= {now})
                   OR ([Status] = {(int)SyncJobStatus.Processing} AND [LockedUntilUtc] <= {now})
                ORDER BY [CreatedAtUtc], [Id]
                """).SingleOrDefaultAsync(cancellationToken);

            if (job is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return null;
            }

            job.MarkStarted(now, TimeSpan.FromMinutes(5));
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return ToDto(job);
        });
    }

    public async Task MarkSucceededAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.SyncJobs.SingleOrDefaultAsync(candidate => candidate.PublicId == id, cancellationToken);
        if (job is null)
            return;
        job.MarkSucceeded(DateTimeOffset.UtcNow);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> RetryOrFailAsync(Guid id, string error, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var job = await db.SyncJobs.SingleOrDefaultAsync(candidate => candidate.PublicId == id, cancellationToken);
        if (job is null)
            return false;
        var retryScheduled = job.RetryOrFail(DateTimeOffset.UtcNow, error);
        await db.SaveChangesAsync(cancellationToken);
        return retryScheduled;
    }

    private static SyncJobDto ToDto(SyncJob job) =>
        new(job.PublicId, job.Status.ToString(), job.Attempts, job.CreatedAtUtc, job.CompletedAtUtc, job.LastError);
}
