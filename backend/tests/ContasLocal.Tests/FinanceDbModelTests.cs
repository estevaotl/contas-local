using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Tests;

public sealed class FinanceDbModelTests
{
    [Fact]
    public void TransactionModel_UsesMoneyPrecisionAndProviderIdUniqueness()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;User Id=sa;Password=NotARealPassword_123!;TrustServerCertificate=True")
            .Options;
        using var db = new FinanceDbContext(options);
        var transaction = db.Model.FindEntityType("ContasLocal.Domain.Entities.FinancialTransaction")!;
        var amount = transaction.FindProperty("Amount")!;
        var installmentPurchaseTotal = transaction.FindProperty("InstallmentPurchaseTotalAmount")!;

        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(2, amount.GetScale());
        Assert.Equal(18, installmentPurchaseTotal.GetPrecision());
        Assert.Equal(2, installmentPurchaseTotal.GetScale());
        Assert.True(transaction.FindProperty("InstallmentNumber")!.IsNullable);
        Assert.True(transaction.FindProperty("TotalInstallments")!.IsNullable);
        Assert.Contains(transaction.GetIndexes(), index => index.IsUnique &&
            index.Properties.Any(property => property.Name == "ProviderTransactionId"));
    }

    [Fact]
    public void InvoiceAnalysisModel_StoresPaymentAndChargeDetails()
    {
        var options = new DbContextOptionsBuilder<FinanceDbContext>()
            .UseSqlServer("Server=localhost;Database=ModelOnly;User Id=sa;Password=NotARealPassword_123!;TrustServerCertificate=True")
            .Options;
        using var db = new FinanceDbContext(options);
        var invoice = db.Model.FindEntityType("ContasLocal.Domain.Entities.Invoice")!;
        var minimumPayment = invoice.FindProperty("MinimumPaymentAmount")!;
        var charges = db.Model.FindEntityType("ContasLocal.Domain.Entities.InvoiceFinanceCharge")!;
        var payments = db.Model.FindEntityType("ContasLocal.Domain.Entities.InvoicePayment")!;

        Assert.Equal(18, minimumPayment.GetPrecision());
        Assert.Equal(2, minimumPayment.GetScale());
        Assert.True(invoice.FindProperty("AllowsInstallments")!.IsNullable);
        Assert.Equal("finance", charges.GetSchema());
        Assert.Equal("finance", payments.GetSchema());
        Assert.Contains(charges.GetForeignKeys(), foreignKey => foreignKey.PrincipalEntityType == invoice);
        Assert.Contains(payments.GetForeignKeys(), foreignKey => foreignKey.PrincipalEntityType == invoice);
    }
}
