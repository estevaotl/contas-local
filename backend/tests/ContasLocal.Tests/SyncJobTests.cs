using ContasLocal.Application.Sync;
using ContasLocal.Domain.Entities;

namespace ContasLocal.Tests;

public sealed class SyncJobTests
{
    [Fact]
    public void RetryOrFail_SchedulesExponentialDelayAndClearsLease()
    {
        var now = DateTimeOffset.UtcNow;
        var job = new SyncJob();
        job.MarkStarted(now, TimeSpan.FromMinutes(5));

        var shouldRetry = job.RetryOrFail(now, "temporary error");

        Assert.True(shouldRetry);
        Assert.Equal(SyncJobStatus.Pending, job.Status);
        Assert.Null(job.LockedUntilUtc);
        Assert.Equal(now.AddSeconds(2), job.AvailableAtUtc);
    }

    [Fact]
    public void RetryOrFail_MarksJobFailedAtAttemptLimit()
    {
        var now = DateTimeOffset.UtcNow;
        var job = new SyncJob { MaxAttempts = 1 };
        job.MarkStarted(now, TimeSpan.FromMinutes(5));

        var shouldRetry = job.RetryOrFail(now, new string('x', 600));

        Assert.False(shouldRetry);
        Assert.Equal(SyncJobStatus.Failed, job.Status);
        Assert.Equal(now, job.CompletedAtUtc);
        Assert.Equal(500, job.LastError!.Length);
    }

    [Fact]
    public async Task EnqueueAsync_TrimsAndValidatesIdempotencyKey()
    {
        var repository = new InMemorySyncJobRepository();
        var service = new SyncJobService(repository);

        var result = await service.EnqueueAsync("  request-42  ", CancellationToken.None);
        var duplicate = await service.EnqueueAsync("request-42", CancellationToken.None);

        Assert.True(result.Created);
        Assert.False(duplicate.Created);
        Assert.Equal(result.Job.Id, duplicate.Job.Id);
        await Assert.ThrowsAsync<ArgumentException>(() => service.EnqueueAsync(" ", CancellationToken.None));
    }

    private sealed class InMemorySyncJobRepository : ISyncJobRepository
    {
        private readonly Dictionary<string, SyncJobDto> jobs = new(StringComparer.Ordinal);

        public Task<EnqueueSyncResult> EnqueueAsync(string idempotencyKey, CancellationToken cancellationToken)
        {
            if (jobs.TryGetValue(idempotencyKey, out var existing))
                return Task.FromResult(new EnqueueSyncResult(existing, false));

            var job = new SyncJobDto(Guid.NewGuid(), "Pending", 0, DateTimeOffset.UtcNow, null, null);
            jobs[idempotencyKey] = job;
            return Task.FromResult(new EnqueueSyncResult(job, true));
        }

        public Task<SyncJobDto?> FindAsync(Guid id, CancellationToken cancellationToken) =>
            Task.FromResult(jobs.Values.SingleOrDefault(job => job.Id == id));

        public Task<SyncJobDto?> ClaimNextAsync(CancellationToken cancellationToken) => Task.FromResult<SyncJobDto?>(null);
        public Task MarkSucceededAsync(Guid id, CancellationToken cancellationToken) => Task.CompletedTask;
        public Task<bool> RetryOrFailAsync(Guid id, string error, CancellationToken cancellationToken) => Task.FromResult(false);
    }
}
