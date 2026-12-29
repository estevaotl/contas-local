using ContasLocal.Application.Transactions;
using ContasLocal.Domain.Entities;
using ContasLocal.Domain.Services;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Invoices;

public sealed class TransactionCategoryService(IDbContextFactory<FinanceDbContext> contextFactory)
    : ITransactionCategoryService
{
    public async Task<bool> SetCategoryAsync(int transactionId, string? category, CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var transaction = await db.Transactions.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == transactionId, cancellationToken);
        if (transaction is null)
            return false;

        var merchantKey = TransactionCategorizer.MerchantKey(
            transaction.MerchantCnpj,
            transaction.MerchantName,
            transaction.Description);
        var rule = await db.MerchantCategoryRules
            .SingleOrDefaultAsync(candidate => candidate.MerchantKey == merchantKey, cancellationToken);

        if (string.IsNullOrWhiteSpace(category))
        {
            if (rule is not null)
            {
                db.MerchantCategoryRules.Remove(rule);
                await db.SaveChangesAsync(cancellationToken);
            }
            return true;
        }

        var displayName = string.IsNullOrWhiteSpace(transaction.MerchantName)
            ? transaction.Description
            : transaction.MerchantName.Trim();
        if (displayName.Length > 160)
            displayName = displayName[..160];

        if (rule is null)
        {
            db.MerchantCategoryRules.Add(new MerchantCategoryRule
            {
                MerchantKey = merchantKey,
                MerchantName = displayName,
                Category = category,
                UpdatedAtUtc = DateTimeOffset.UtcNow
            });
        }
        else
        {
            rule.MerchantName = displayName;
            rule.Category = category;
            rule.UpdatedAtUtc = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
