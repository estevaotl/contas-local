namespace ContasLocal.Application.Invoices;

public sealed record InvoiceLineDto(
    int TransactionId,
    DateOnly PostedOn,
    string Description,
    decimal Amount,
    string Category,
    bool IsCategoryCustom,
    string AccountName,
    int? InstallmentNumber,
    int? TotalInstallments,
    decimal? InstallmentPurchaseTotalAmount,
    string? PaymentType,
    DateOnly? PurchaseDate,
    string? ProviderStatus,
    string? BillForecastMonth,
    string? OperationType,
    string? OperationTypeAdditionalInfo,
    string? ProviderCategory,
    string? MerchantName,
    string? MerchantBusinessName,
    string? MerchantCnpj,
    string? MerchantCnae,
    string? MerchantCategory,
    int? PayeeMcc,
    DateOnly? BillPostDate,
    DateTimeOffset? TransactionDateTime,
    string? FeeType,
    string? FeeTypeAdditionalInfo,
    string? OtherCreditsType,
    string? OtherCreditsAdditionalInfo);

public sealed record InvoiceFinanceChargeDto(
    string Type,
    decimal Amount,
    string CurrencyCode,
    string? AdditionalInfo);

public sealed record InvoicePaymentDto(
    string ValueType,
    DateOnly? PaymentDate,
    string? PaymentMode,
    decimal Amount,
    string CurrencyCode);

public sealed record InvoiceDto(
    int AccountId,
    string Bank,
    string AccountName,
    decimal TotalAmount,
    string CurrencyCode,
    DateOnly? DueDate,
    DateOnly? ClosingDate,
    string Source,
    decimal? MinimumPaymentAmount,
    bool? AllowsInstallments,
    IReadOnlyList<InvoiceFinanceChargeDto> FinanceCharges,
    IReadOnlyList<InvoicePaymentDto> Payments,
    IReadOnlyList<InvoiceLineDto> Lines);

public sealed record InvoiceMonthResponse(
    string Month,
    IReadOnlyList<InvoiceDto> Invoices,
    int TransactionCount,
    string? Note);

public interface IInvoiceQuery
{
    Task<InvoiceMonthResponse> GetMonthAsync(string month, int? accountId, CancellationToken cancellationToken, string? institutionBank = null);
}
