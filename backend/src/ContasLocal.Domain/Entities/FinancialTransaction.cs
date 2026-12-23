namespace ContasLocal.Domain.Entities;

public sealed class FinancialTransaction
{
    public int Id { get; set; }
    public int AccountId { get; set; }
    public Account Account { get; set; } = null!;
    public DateOnly PostedOn { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public string Category { get; set; } = "Outros";
    public string? BillMonth { get; set; }
    public string? ProviderBillId { get; set; }
    public int? InstallmentNumber { get; set; }
    public int? TotalInstallments { get; set; }
    public decimal? InstallmentPurchaseTotalAmount { get; set; }
    public string? PaymentType { get; set; }
    public DateOnly? PurchaseDate { get; set; }
    public string? ProviderStatus { get; set; }
    public string? BillForecastMonth { get; set; }
    public string? OperationType { get; set; }
    public string? OperationTypeAdditionalInfo { get; set; }
    public string? ProviderCategory { get; set; }
    public string? ProviderCategoryId { get; set; }
    public string? MerchantName { get; set; }
    public string? MerchantBusinessName { get; set; }
    public string? MerchantCnpj { get; set; }
    public string? MerchantCnae { get; set; }
    public string? MerchantCategory { get; set; }
    public int? PayeeMcc { get; set; }
    public DateOnly? BillPostDate { get; set; }
    public DateTimeOffset? TransactionDateTime { get; set; }
    public string? FeeType { get; set; }
    public string? FeeTypeAdditionalInfo { get; set; }
    public string? OtherCreditsType { get; set; }
    public string? OtherCreditsAdditionalInfo { get; set; }
    public string Provider { get; set; } = "pluggy";
    public string? ProviderTransactionId { get; set; }
    public string? Fingerprint { get; set; }
    public string Notes { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
