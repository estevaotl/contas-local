namespace ContasLocal.Domain.Entities;

public sealed class InvoicePayment
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public string? ProviderPaymentId { get; set; }
    public string ValueType { get; set; } = "UNKNOWN";
    public DateOnly? PaymentDate { get; set; }
    public string? PaymentMode { get; set; }
    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "BRL";
}
