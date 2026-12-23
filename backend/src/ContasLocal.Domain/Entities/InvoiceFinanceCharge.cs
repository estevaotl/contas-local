namespace ContasLocal.Domain.Entities;

public sealed class InvoiceFinanceCharge
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public string? ProviderChargeId { get; set; }
    public string Type { get; set; } = "OTHER";
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "BRL";
    public string? AdditionalInfo { get; set; }
}
