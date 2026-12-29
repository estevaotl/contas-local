using ContasLocal.Application.Institutions;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Institutions;

public sealed class InstitutionQueryRepository(IDbContextFactory<FinanceDbContext> contextFactory)
    : IInstitutionQuery
{
    public async Task<IReadOnlyList<InstitutionDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var accounts = await db.Accounts.AsNoTracking()
            .OrderBy(account => account.Bank)
            .ThenBy(account => account.Name)
            .Select(account => new
            {
                account.Bank,
                account.Provider,
                Account = new InstitutionAccountDto(account.Id, account.Name, account.Kind)
            })
            .ToListAsync(cancellationToken);

        return accounts
            .GroupBy(account => new { account.Bank, account.Provider })
            .Select(group => new InstitutionDto(
                group.Key.Bank,
                group.Key.Provider,
                group.Select(account => account.Account).ToArray()))
            .OrderBy(institution => institution.Bank)
            .ToArray();
    }
}
