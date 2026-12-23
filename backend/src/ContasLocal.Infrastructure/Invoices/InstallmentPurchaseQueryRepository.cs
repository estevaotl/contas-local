using ContasLocal.Application.Invoices;
using ContasLocal.Domain.Entities;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Invoices;

public sealed class InstallmentPurchaseQueryRepository(IDbContextFactory<FinanceDbContext> contextFactory)
    : IInstallmentPurchaseQuery
{
    public async Task<IReadOnlyList<InstallmentPurchaseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var transactions = await db.Transactions.AsNoTracking()
            .Include(transaction => transaction.Account)
            .Where(transaction => transaction.Account.Kind == "cartao"
                && transaction.TotalInstallments > 1
                && transaction.InstallmentNumber != null)
            .ToListAsync(cancellationToken);

        var grouped = transactions
            .Select(transaction => new GroupCandidate(transaction,
                transaction.PurchaseDate ?? EstimatePurchaseDate(transaction)))
            .GroupBy(candidate => new InstallmentGroupKey(
                candidate.Transaction.AccountId,
                NormalizeDescription(candidate.Transaction.Description),
                candidate.PurchaseDate,
                candidate.Transaction.TotalInstallments!.Value,
                candidate.Transaction.InstallmentPurchaseTotalAmount));

        return grouped
            .Select(ToDto)
            .OrderByDescending(purchase => purchase.RemainingInstallments > 0)
            .ThenBy(purchase => purchase.PurchaseDate)
            .ThenBy(purchase => purchase.Description)
            .ToArray();
    }

    private static InstallmentPurchaseDto ToDto(IGrouping<InstallmentGroupKey, GroupCandidate> group)
    {
        var occurrences = group.Select(candidate => new InstallmentOccurrence(
                candidate.Transaction.InstallmentNumber!.Value,
                candidate.Transaction.Amount,
                candidate.Transaction.ProviderStatus,
                candidate.Transaction.PostedOn,
                candidate.Transaction.BillForecastMonth))
            .ToArray();
        var progress = InstallmentProgressCalculator.Calculate(group.Key.TotalInstallments,
            group.Key.PurchaseTotalAmount, occurrences);
        var representative = group
            .OrderByDescending(candidate => string.Equals(candidate.Transaction.ProviderStatus, "PENDING", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(candidate => candidate.Transaction.InstallmentNumber)
            .ThenByDescending(candidate => candidate.Transaction.PostedOn)
            .First();
        var latest = representative.Transaction;
        var totalInstallments = group.Key.TotalInstallments;
        var purchaseTotal = group.Key.PurchaseTotalAmount is { } value ? Math.Abs(value) : (decimal?)null;

        return new InstallmentPurchaseDto(
            latest.AccountId,
            latest.Account.Bank,
            latest.Account.Name,
            latest.Description,
            latest.Category,
            group.Key.PurchaseDate,
            group.All(candidate => candidate.Transaction.PurchaseDate is null),
            progress.LastConfirmedInstallment,
            totalInstallments,
            progress.InstallmentAmount,
            purchaseTotal,
            progress.EstimatedTotalAmount,
            purchaseTotal is null,
            progress.UpcomingInstallmentNumber,
            progress.RemainingInstallments,
            progress.EstimatedRemainingAmount,
            progress.ProviderStatus,
            progress.BillForecastMonth,
            latest.OperationType);
    }

    private static DateOnly EstimatePurchaseDate(FinancialTransaction transaction)
    {
        var installmentNumber = Math.Max(1, transaction.InstallmentNumber ?? 1);
        return transaction.PostedOn.AddMonths(1 - installmentNumber);
    }

    private static string NormalizeDescription(string description) =>
        string.Join(' ', description.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)).ToUpperInvariant();

    private sealed record GroupCandidate(FinancialTransaction Transaction, DateOnly PurchaseDate);

    private sealed record InstallmentGroupKey(
        int AccountId,
        string Description,
        DateOnly PurchaseDate,
        int TotalInstallments,
        decimal? PurchaseTotalAmount);
}
