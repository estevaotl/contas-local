namespace ContasLocal.Application.Invoices;

public sealed record InstallmentPurchaseDto(
    int AccountId,
    string Bank,
    string AccountName,
    string Description,
    string Category,
    DateOnly PurchaseDate,
    bool PurchaseDateIsEstimated,
    int CurrentInstallment,
    int TotalInstallments,
    decimal InstallmentAmount,
    decimal? PurchaseTotalAmount,
    decimal EstimatedTotalAmount,
    bool TotalAmountIsEstimated,
    int? UpcomingInstallmentNumber,
    int RemainingInstallments,
    decimal EstimatedRemainingAmount,
    string? ProviderStatus,
    string? BillForecastMonth,
    string? OperationType);

public interface IInstallmentPurchaseQuery
{
    Task<IReadOnlyList<InstallmentPurchaseDto>> GetAllAsync(CancellationToken cancellationToken);
}
