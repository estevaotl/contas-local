using ContasLocal.Application.Invoices;
using ContasLocal.Domain.Entities;
using ContasLocal.Domain.Services;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Invoices;

public sealed class InvoiceQueryRepository(IDbContextFactory<FinanceDbContext> contextFactory) : IInvoiceQuery
{
    public async Task<InvoiceMonthResponse> GetMonthAsync(string month, int? accountId, CancellationToken cancellationToken, string? institutionBank = null)
    {
        if (!DateOnly.TryParseExact($"{month}-01", "yyyy-MM-dd", out _))
            throw new ArgumentException("Month must use the YYYY-MM format.", nameof(month));

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        IQueryable<Invoice> invoiceQuery = db.Invoices.AsNoTracking().Include(invoice => invoice.Account)
            .Include(invoice => invoice.FinanceCharges).Include(invoice => invoice.Payments)
            .Where(invoice => invoice.BillMonth == month);
        if (accountId.HasValue)
            invoiceQuery = invoiceQuery.Where(invoice => invoice.AccountId == accountId.Value);
        if (!string.IsNullOrWhiteSpace(institutionBank))
            invoiceQuery = invoiceQuery.Where(invoice => invoice.Account.Bank == institutionBank);

        var invoices = await invoiceQuery.OrderBy(invoice => invoice.Account.Bank).ThenBy(invoice => invoice.Account.Name).ToListAsync(cancellationToken);
        var accountsWithOfficialInvoices = invoices.Select(invoice => invoice.AccountId).ToHashSet();
        IQueryable<FinancialTransaction> transactionQuery = db.Transactions.AsNoTracking().Include(transaction => transaction.Account)
            .Where(transaction => transaction.Account.Kind == "cartao" && transaction.BillMonth == month);
        if (accountId.HasValue)
            transactionQuery = transactionQuery.Where(transaction => transaction.AccountId == accountId.Value);
        if (!string.IsNullOrWhiteSpace(institutionBank))
            transactionQuery = transactionQuery.Where(transaction => transaction.Account.Bank == institutionBank);
        var transactions = await transactionQuery.OrderBy(transaction => transaction.Account.Bank)
            .ThenBy(transaction => transaction.Account.Name).ThenByDescending(transaction => transaction.PostedOn)
            .ThenByDescending(transaction => transaction.Id).ToListAsync(cancellationToken);
        var categoryRules = await db.MerchantCategoryRules.AsNoTracking().ToListAsync(cancellationToken);
        var rulesByMerchant = categoryRules.ToDictionary(rule => rule.MerchantKey, StringComparer.Ordinal);

        var invoiceDtos = new List<InvoiceDto>();
        foreach (var invoice in invoices)
        {
            var lines = transactions.Where(transaction => transaction.AccountId == invoice.AccountId &&
                    (transaction.ProviderBillId == invoice.ProviderBillId || transaction.ProviderBillId == null))
                .Select(transaction => ToLine(transaction, rulesByMerchant)).ToArray();
            invoiceDtos.Add(new InvoiceDto(invoice.AccountId, invoice.Account.Bank, invoice.Account.Name,
                invoice.TotalAmount, invoice.CurrencyCode, invoice.DueDate, invoice.ClosingDate,
                invoice.Account.Provider == "demo" ? "demo" : "official",
                invoice.MinimumPaymentAmount, invoice.AllowsInstallments,
                invoice.FinanceCharges.OrderBy(charge => charge.Type)
                    .Select(charge => new InvoiceFinanceChargeDto(charge.Type, charge.Amount, charge.CurrencyCode, charge.AdditionalInfo)).ToArray(),
                invoice.Payments.OrderByDescending(payment => payment.PaymentDate)
                    .Select(payment => new InvoicePaymentDto(payment.ValueType, payment.PaymentDate, payment.PaymentMode,
                        payment.Amount, payment.CurrencyCode)).ToArray(), lines));
        }

        foreach (var accountTransactions in transactions.Where(transaction => !accountsWithOfficialInvoices.Contains(transaction.AccountId))
                     .GroupBy(transaction => transaction.AccountId))
        {
            var account = accountTransactions.First().Account;
            var normalizedTotal = accountTransactions.Sum(transaction =>
                transaction.Provider == "pluggy" ? transaction.Amount : -transaction.Amount);
            invoiceDtos.Add(new InvoiceDto(account.Id, account.Bank, account.Name, normalizedTotal, "BRL", null, null,
                "estimated", null, null, [], [], accountTransactions.Select(transaction => ToLine(transaction, rulesByMerchant)).ToArray()));
        }

        var transactionCount = invoiceDtos.Sum(invoice => invoice.Lines.Count);
        var note = invoiceDtos.Count == 0
            ? "No invoice or card transactions were returned for this month."
            : invoiceDtos.Any(invoice => invoice.Source == "estimated")
                ? "Estimated totals use transactions already returned by the institution."
                : null;
        return new InvoiceMonthResponse(month, invoiceDtos, transactionCount, note);
    }

    private static InvoiceLineDto ToLine(
        FinancialTransaction transaction,
        IReadOnlyDictionary<string, MerchantCategoryRule> rulesByMerchant)
    {
        var key = TransactionCategorizer.MerchantKey(transaction.MerchantCnpj, transaction.MerchantName, transaction.Description);
        var hasCustomCategory = rulesByMerchant.TryGetValue(key, out var rule);
        return new InvoiceLineDto(transaction.Id, transaction.PostedOn, transaction.Description, transaction.Amount,
            hasCustomCategory ? rule!.Category : transaction.Category, hasCustomCategory, transaction.Account.Name,
            transaction.InstallmentNumber, transaction.TotalInstallments, transaction.InstallmentPurchaseTotalAmount,
            transaction.PaymentType, transaction.PurchaseDate, transaction.ProviderStatus, transaction.BillForecastMonth,
            transaction.OperationType, transaction.OperationTypeAdditionalInfo, transaction.ProviderCategory,
            transaction.MerchantName, transaction.MerchantBusinessName, transaction.MerchantCnpj,
            transaction.MerchantCnae, transaction.MerchantCategory, transaction.PayeeMcc, transaction.BillPostDate,
            transaction.TransactionDateTime, transaction.FeeType, transaction.FeeTypeAdditionalInfo,
            transaction.OtherCreditsType, transaction.OtherCreditsAdditionalInfo);
    }
}
