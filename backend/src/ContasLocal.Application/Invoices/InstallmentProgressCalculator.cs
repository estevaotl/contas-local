namespace ContasLocal.Application.Invoices;

public sealed record InstallmentOccurrence(
    int Number,
    decimal Amount,
    string? ProviderStatus,
    DateOnly PostedOn,
    string? BillForecastMonth);

public sealed record InstallmentProgressResult(
    int LastConfirmedInstallment,
    int? UpcomingInstallmentNumber,
    int RemainingInstallments,
    decimal InstallmentAmount,
    decimal EstimatedTotalAmount,
    decimal EstimatedRemainingAmount,
    string? ProviderStatus,
    string? BillForecastMonth);

public static class InstallmentProgressCalculator
{
    public static InstallmentProgressResult Calculate(
        int totalInstallments,
        decimal? purchaseTotalAmount,
        IReadOnlyCollection<InstallmentOccurrence> occurrences)
    {
        if (totalInstallments < 1)
            throw new ArgumentOutOfRangeException(nameof(totalInstallments));

        var knownInstallments = occurrences
            .Where(occurrence => occurrence.Number > 0 && occurrence.Number <= totalInstallments)
            .GroupBy(occurrence => occurrence.Number)
            .Select(group => group
                .OrderBy(occurrence => IsPending(occurrence.ProviderStatus) ? 1 : 0)
                .ThenByDescending(occurrence => occurrence.PostedOn)
                .First())
            .OrderBy(occurrence => occurrence.Number)
            .ToArray();

        var confirmedInstallments = knownInstallments
            .Where(occurrence => !IsPending(occurrence.ProviderStatus))
            .ToArray();
        var lastConfirmed = confirmedInstallments.Length == 0
            ? 0
            : confirmedInstallments.Max(occurrence => occurrence.Number);
        var remainingInstallments = Math.Max(0, totalInstallments - lastConfirmed);
        var nextPending = knownInstallments
            .Where(occurrence => occurrence.Number > lastConfirmed && IsPending(occurrence.ProviderStatus))
            .OrderBy(occurrence => occurrence.Number)
            .FirstOrDefault();
        var mostRecent = knownInstallments.LastOrDefault();
        var referenceAmount = Math.Abs(nextPending?.Amount ?? mostRecent?.Amount ?? 0m);

        var amountByInstallment = knownInstallments.ToDictionary(
            occurrence => occurrence.Number,
            occurrence => Math.Abs(occurrence.Amount));
        var observedAmount = amountByInstallment.Values.Sum();
        var missingInstallments = Math.Max(0, totalInstallments - amountByInstallment.Count);
        var estimatedTotal = purchaseTotalAmount is { } total
            ? Math.Abs(total)
            : observedAmount + missingInstallments * referenceAmount;

        var confirmedAmount = amountByInstallment
            .Where(pair => pair.Key <= lastConfirmed)
            .Sum(pair => pair.Value);
        var remainingKnownAmount = amountByInstallment
            .Where(pair => pair.Key > lastConfirmed)
            .Sum(pair => pair.Value);
        var remainingKnownCount = amountByInstallment.Count(pair => pair.Key > lastConfirmed);
        var estimatedRemaining = purchaseTotalAmount is { } purchaseTotal
            ? Math.Max(0m, Math.Abs(purchaseTotal) - confirmedAmount)
            : remainingKnownAmount + Math.Max(0, remainingInstallments - remainingKnownCount) * referenceAmount;

        return new InstallmentProgressResult(
            lastConfirmed,
            nextPending?.Number,
            remainingInstallments,
            referenceAmount,
            estimatedTotal,
            estimatedRemaining,
            nextPending?.ProviderStatus ?? mostRecent?.ProviderStatus,
            nextPending?.BillForecastMonth ?? mostRecent?.BillForecastMonth);
    }

    private static bool IsPending(string? status) =>
        string.Equals(status, "PENDING", StringComparison.OrdinalIgnoreCase);
}
