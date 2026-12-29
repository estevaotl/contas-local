using ContasLocal.Application.Invoices;

namespace ContasLocal.Application.Reports;

public sealed record CreateReportRequest(string Month, string Format, string? InstitutionBank);

public sealed record ReportJobDto(
    Guid Id,
    string Month,
    string Format,
    string? InstitutionBank,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? LastError,
    string? FileName);

public sealed record ReportFile(string FileName, string ContentType, byte[] Content);

public sealed record ReportExportResult(string FileName, string ContentType, byte[] Content);

public interface IReportJobService
{
    Task<ReportJobDto> CreateAsync(string month, string format, string? institutionBank, CancellationToken cancellationToken);
    Task<ReportJobDto?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<ReportFile?> FindFileAsync(Guid id, CancellationToken cancellationToken);
}

public interface IReportJobRepository
{
    Task<ReportJobDto> CreateAsync(string month, string format, string? institutionBank, CancellationToken cancellationToken);
    Task<ReportJobDto?> FindAsync(Guid id, CancellationToken cancellationToken);
    Task<ReportFile?> FindFileAsync(Guid id, CancellationToken cancellationToken);
    Task<ReportJobDto?> ClaimNextAsync(CancellationToken cancellationToken);
    Task MarkSucceededAsync(Guid id, ReportExportResult result, CancellationToken cancellationToken);
    Task<bool> RetryOrFailAsync(Guid id, string error, CancellationToken cancellationToken);
}

public interface IReportExporter
{
    ReportExportResult Export(InvoiceMonthResponse month, string format);
}
