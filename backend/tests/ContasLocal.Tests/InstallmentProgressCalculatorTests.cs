using ContasLocal.Application.Invoices;

namespace ContasLocal.Tests;

public sealed class InstallmentProgressCalculatorTests
{
    [Fact]
    public void Calculate_PendingNextInstallment_DoesNotAdvanceConfirmedProgress()
    {
        var occurrences = new[]
        {
            new InstallmentOccurrence(1, 100m, "POSTED", new DateOnly(2026, 11, 10), null),
            new InstallmentOccurrence(2, 100m, "POSTED", new DateOnly(2026, 12, 10), null),
            new InstallmentOccurrence(3, 100m, "PENDING", new DateOnly(2026, 12, 20), "2027-01")
        };

        var result = InstallmentProgressCalculator.Calculate(4, null, occurrences);

        Assert.Equal(2, result.LastConfirmedInstallment);
        Assert.Equal(3, result.UpcomingInstallmentNumber);
        Assert.Equal(2, result.RemainingInstallments);
        Assert.Equal(100m, result.InstallmentAmount);
        Assert.Equal(400m, result.EstimatedTotalAmount);
        Assert.Equal(200m, result.EstimatedRemainingAmount);
        Assert.Equal("PENDING", result.ProviderStatus);
        Assert.Equal("2027-01", result.BillForecastMonth);
    }

    [Fact]
    public void Calculate_PendingFinalInstallment_DoesNotMarkPlanComplete()
    {
        var occurrences = new[]
        {
            new InstallmentOccurrence(1, 75m, "POSTED", new DateOnly(2026, 10, 5), null),
            new InstallmentOccurrence(2, 75m, "POSTED", new DateOnly(2026, 11, 5), null),
            new InstallmentOccurrence(3, 75m, "PENDING", new DateOnly(2026, 12, 5), "2027-01")
        };

        var result = InstallmentProgressCalculator.Calculate(3, null, occurrences);

        Assert.Equal(2, result.LastConfirmedInstallment);
        Assert.Equal(3, result.UpcomingInstallmentNumber);
        Assert.Equal(1, result.RemainingInstallments);
        Assert.Equal(75m, result.EstimatedRemainingAmount);
    }

    [Fact]
    public void Calculate_OfficialTotalSubtractsOnlyConfirmedInstallments()
    {
        var occurrences = new[]
        {
            new InstallmentOccurrence(1, 100m, "POSTED", new DateOnly(2026, 10, 5), null),
            new InstallmentOccurrence(2, 110m, "POSTED", new DateOnly(2026, 11, 5), null),
            new InstallmentOccurrence(3, 120m, "PENDING", new DateOnly(2026, 12, 5), "2027-01")
        };

        var result = InstallmentProgressCalculator.Calculate(4, 450m, occurrences);

        Assert.Equal(450m, result.EstimatedTotalAmount);
        Assert.Equal(240m, result.EstimatedRemainingAmount);
    }
}
