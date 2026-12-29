namespace ContasLocal.Application.Reports;

public sealed class ReportJobService(IReportJobRepository repository) : IReportJobService
{
    private static readonly HashSet<string> SupportedFormats = ["pdf", "xls", "xlsx", "csv"];

    public Task<ReportJobDto> CreateAsync(string month, string format, string? institutionBank, CancellationToken cancellationToken)
    {
        if (!DateOnly.TryParseExact($"{month}-01", "yyyy-MM-dd", out _))
            throw new ArgumentException("O mês deve estar no formato AAAA-MM.", nameof(month));

        var normalizedFormat = format.Trim().ToLowerInvariant();
        if (!SupportedFormats.Contains(normalizedFormat))
            throw new ArgumentException("Formato não suportado. Use PDF, XLS, XLSX ou CSV.", nameof(format));

        var normalizedInstitution = string.IsNullOrWhiteSpace(institutionBank) ? null : institutionBank.Trim();
        if (normalizedInstitution?.Length > 80)
            throw new ArgumentException("O nome da instituição deve ter até 80 caracteres.", nameof(institutionBank));

        return repository.CreateAsync(month, normalizedFormat, normalizedInstitution, cancellationToken);
    }

    public Task<ReportJobDto?> FindAsync(Guid id, CancellationToken cancellationToken) =>
        repository.FindAsync(id, cancellationToken);

    public Task<ReportFile?> FindFileAsync(Guid id, CancellationToken cancellationToken) =>
        repository.FindFileAsync(id, cancellationToken);
}
