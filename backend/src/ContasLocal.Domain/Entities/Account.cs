namespace ContasLocal.Domain.Entities;

public sealed class Account
{
    public int Id { get; set; }
    public string Bank { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = "conta";
    public string Provider { get; set; } = "pluggy";
    public string? ExternalItemId { get; set; }
    public string? ExternalAccountId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public List<FinancialTransaction> Transactions { get; set; } = [];
    public List<Invoice> Invoices { get; set; } = [];
}
