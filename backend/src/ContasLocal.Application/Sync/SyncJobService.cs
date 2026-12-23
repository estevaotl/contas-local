namespace ContasLocal.Application.Sync;

public sealed class SyncJobService(ISyncJobRepository repository) : ISyncJobService
{
    public Task<EnqueueSyncResult> EnqueueAsync(string idempotencyKey, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 128)
            throw new ArgumentException("The Idempotency-Key header must contain 1 to 128 characters.", nameof(idempotencyKey));

        return repository.EnqueueAsync(idempotencyKey.Trim(), cancellationToken);
    }

    public Task<SyncJobDto?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        repository.FindAsync(id, cancellationToken);
}
