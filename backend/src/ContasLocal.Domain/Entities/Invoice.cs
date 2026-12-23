namespace ContasLocal.Domain.Entities;

public sealed class Invoice
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public string ProviderBillId { get; set; } = string.Empty;
    public string BillMonth { get; set; } = string.Empty;
    public DateOnly? DueDate { get; set; }
    public DateOnly? ClosingDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string CurrencyCode { get; set; } = "BRL";
    public decimal? MinimumPaymentAmount { get; set; }
    public bool? AllowsInstallments { get; set; }
    public ICollection<InvoiceFinanceCharge> FinanceCharges { get; set; } = new List<InvoiceFinanceCharge>();
    public ICollection<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
}
