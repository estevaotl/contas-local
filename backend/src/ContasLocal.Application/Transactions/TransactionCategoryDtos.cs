namespace ContasLocal.Application.Transactions;

public sealed record TransactionCategoryRequest(string? Category);

public interface ITransactionCategoryService
{
    Task<bool> SetCategoryAsync(int transactionId, string? category, CancellationToken cancellationToken);
}
