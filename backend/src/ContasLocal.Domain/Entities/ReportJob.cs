namespace ContasLocal.Domain.Entities;

public enum ReportJobStatus
{
    Pending = 0,
    Processing = 1,
    Succeeded = 2,
    Failed = 3
}

public sealed class ReportJob
{
    public int Id { get; set; }
    public Guid PublicId { get; set; } = Guid.NewGuid();
    public string Month { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public string? InstitutionBank { get; set; }
    public ReportJobStatus Status { get; set; } = ReportJobStatus.Pending;
    public int Attempts { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset AvailableAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LockedUntilUtc { get; set; }
    public DateTimeOffset? CompletedAtUtc { get; set; }
    public string? LastError { get; set; }
    public string? FileName { get; set; }
    public string? ContentType { get; set; }
    public byte[]? Content { get; set; }

    public void MarkStarted(DateTimeOffset now, TimeSpan lease)
    {
        Status = ReportJobStatus.Processing;
        Attempts++;
        LockedUntilUtc = now.Add(lease);
        LastError = null;
    }

    public void MarkSucceeded(DateTimeOffset now, string fileName, string contentType, byte[] content)
    {
        Status = ReportJobStatus.Succeeded;
        LockedUntilUtc = null;
        CompletedAtUtc = now;
        LastError = null;
        FileName = fileName;
        ContentType = contentType;
        Content = content;
    }

    public bool RetryOrFail(DateTimeOffset now, string error)
    {
        LastError = error.Length > 500 ? error[..500] : error;
        LockedUntilUtc = null;
        if (Attempts >= 3)
        {
            Status = ReportJobStatus.Failed;
            CompletedAtUtc = now;
            return false;
        }

        Status = ReportJobStatus.Pending;
        AvailableAtUtc = now.AddSeconds(Math.Min(60, Math.Pow(2, Attempts)));
        return true;
    }
}
