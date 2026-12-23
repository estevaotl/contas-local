namespace ContasLocal.Domain.Entities;

public enum SyncJobStatus
{
    Pending = 0,
    Processing = 1,
    Succeeded = 2,
    Failed = 3
}

public sealed class SyncJob
{
    public int Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public string IdempotencyKey { get; set; } = string.Empty;
    public SyncJobStatus Status { get; set; } = SyncJobStatus.Pending;
    public int Attempts { get; set; }
    public int MaxAttempts { get; set; } = 5;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset AvailableAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LockedUntilUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? LastError { get; set; }

    public void MarkStarted(DateTimeOffset now, TimeSpan lease)
    {
        Status = SyncJobStatus.Processing;
        Attempts++;
        LockedUntilUtc = now.Add(lease);
        LastError = null;
    }

    public bool RetryOrFail(DateTimeOffset now, string error)
    {
        LastError = error.Length > 500 ? error[..500] : error;
        LockedUntilUtc = null;
        if (Attempts >= MaxAttempts)
        {
            Status = SyncJobStatus.Failed;
            CompletedAtUtc = now;
            return false;
        }

        Status = SyncJobStatus.Pending;
        var delaySeconds = Math.Min(300, Math.Pow(2, Attempts));
        AvailableAtUtc = now.AddSeconds(delaySeconds);
        return true;
    }

    public void MarkSucceeded(DateTimeOffset now)
    {
        Status = SyncJobStatus.Succeeded;
        LockedUntilUtc = null;
        CompletedAtUtc = now;
        LastError = null;
    }
}
