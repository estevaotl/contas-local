using System.Globalization;
using ContasLocal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Persistence;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(
        FinanceDbContext db,
        bool enabled,
        CancellationToken cancellationToken)
    {
        if (!enabled)
            return;

        var existingAccounts = await db.Accounts.AsNoTracking().ToListAsync(cancellationToken);
        if (existingAccounts.Any(account => !string.Equals(account.Provider, "demo", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("A demonstração usa um banco separado e não pode ser iniciada sobre dados pessoais.");
        if (existingAccounts.Count > 0)
            return;

        var currentMonth = DateOnly.FromDateTime(DateTime.UtcNow);
        var accounts = new[]
        {
            new Account { Bank = "Banco Aurora", Name = "Cartão principal", Kind = "cartao", Provider = "demo" },
            new Account { Bank = "Banco Horizonte", Name = "Cartão cotidiano", Kind = "cartao", Provider = "demo" }
        };
        db.Accounts.AddRange(accounts);

        for (var monthOffset = -2; monthOffset <= 0; monthOffset++)
        {
            var month = currentMonth.AddMonths(monthOffset);
            var monthKey = month.ToString("yyyy-MM", CultureInfo.InvariantCulture);
            var monthIndex = monthOffset + 2;
            for (var accountIndex = 0; accountIndex < accounts.Length; accountIndex++)
            {
                var account = accounts[accountIndex];
                var billId = $"demo-{accountIndex + 1}-{monthKey}";
                var entries = accountIndex == 0
                    ? BuildAuroraEntries(month, monthIndex)
                    : BuildHorizonteEntries(month, monthIndex);
                var total = entries.Sum(entry => entry.Amount);
                var closingDate = new DateOnly(month.Year, month.Month, DateTime.DaysInMonth(month.Year, month.Month));
                var dueDate = month.AddMonths(1).AddDays(9);
                var invoice = new Invoice
                {
                    Account = account,
                    ProviderBillId = billId,
                    BillMonth = monthKey,
                    ClosingDate = closingDate,
                    DueDate = dueDate,
                    TotalAmount = total,
                    CurrencyCode = "BRL",
                    MinimumPaymentAmount = Math.Round(total * 0.15m, 2),
                    AllowsInstallments = true
                };
                db.Invoices.Add(invoice);

                for (var entryIndex = 0; entryIndex < entries.Count; entryIndex++)
                {
                    var entry = entries[entryIndex];
                    db.Transactions.Add(new FinancialTransaction
                    {
                        Account = account,
                        PostedOn = month.AddDays(entry.Day - 1),
                        Description = entry.Description,
                        Amount = entry.Amount,
                        Category = entry.Category,
                        MerchantName = entry.MerchantName,
                        Provider = "demo",
                        ProviderTransactionId = $"demo-{accountIndex + 1}-{monthKey}-{entryIndex + 1}",
                        ProviderBillId = billId,
                        BillMonth = monthKey,
                        InstallmentNumber = entry.InstallmentNumber,
                        TotalInstallments = entry.TotalInstallments,
                        InstallmentPurchaseTotalAmount = entry.PurchaseTotal,
                        PurchaseDate = entry.PurchaseDate,
                        PaymentType = entry.TotalInstallments is > 1 ? "INSTALLMENT" : "SINGLE"
                    });
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static List<DemoEntry> BuildAuroraEntries(DateOnly month, int monthIndex) =>
    [
        new("Mercado Bom Dia", 268.35m + monthIndex * 18m, "Mercado", "Mercado Bom Dia", 5),
        new("Café da Praça", 32.50m + monthIndex * 2m, "Alimentação", "Café da Praça", 9),
        new("Spotify Premium", 21.90m, "Lazer", "Spotify", 13),
        new("Notebook parcela", 289.90m, "Compras", "Loja Exemplo", 18,
            monthIndex + 1, 12, 3478.80m, month.AddMonths(-monthIndex - 1).AddDays(3))
    ];

    private static List<DemoEntry> BuildHorizonteEntries(DateOnly month, int monthIndex) =>
    [
        new("Farmácia Central", 58.70m + monthIndex * 4m, "Saúde", "Farmácia Central", 4),
        new("Viagem de aplicativo", 27.40m + monthIndex * 3m, "Transporte", "Vai e Vem", 11),
        new("Mercado da Vila", 143.20m + monthIndex * 11m, "Mercado", "Mercado da Vila", 17),
        new("Cinema Estação", 44m, "Lazer", "Cinema Estação", 22)
    ];

    private sealed record DemoEntry(
        string Description,
        decimal Amount,
        string Category,
        string MerchantName,
        int Day,
        int? InstallmentNumber = null,
        int? TotalInstallments = null,
        decimal? PurchaseTotal = null,
        DateOnly? PurchaseDate = null);
}
