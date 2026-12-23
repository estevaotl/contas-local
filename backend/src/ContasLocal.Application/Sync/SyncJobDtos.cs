namespace ContasLocal.Application.Sync;

public sealed record SyncJobDto(
    Guid Id,
    string Status,
    int Attempts,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? LastError);

public sealed record EnqueueSyncResult(SyncJobDto Job, bool Created);

public interface ISyncJobService
{
    Task<EnqueueSyncResult> EnqueueAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<SyncJobDto?> FindAsync(Guid id, CancellationToken cancellationToken);
}

public interface ISyncJobRepository
{
    Task<EnqueueSyncResult> EnqueueAsync(string idempotencyKey, CancellationToken cancellationToken);
    Task<SyncJobDto?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<SyncJobDto?> ClaimNextAsync(CancellationToken cancellationToken);
    Task MarkSucceededAsync(Guid id, CancellationToken cancellationToken);
    Task<bool> RetryOrFailAsync(Guid id, string error, CancellationToken cancellationToken);
}

public interface IPluggySyncRunner
{
    Task RunAsync(CancellationToken cancellationToken);
}
