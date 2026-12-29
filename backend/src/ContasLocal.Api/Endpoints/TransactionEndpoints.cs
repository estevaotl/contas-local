using ContasLocal.Application.Transactions;

namespace ContasLocal.Api.Endpoints;

public static class TransactionEndpoints
{
    public static RouteGroupBuilder MapTransactionEndpoints(this RouteGroupBuilder api)
    {
        api.MapPatch("/transactions/{id:int}/category", async (
                int id,
                TransactionCategoryRequest request,
                ITransactionCategoryService categories,
                CancellationToken cancellationToken) =>
            {
                var category = string.IsNullOrWhiteSpace(request.Category) ? null : request.Category.Trim();
                if (category?.Length > 80)
                    return Results.ValidationProblem(new Dictionary<string, string[]>
                    {
                        ["category"] = ["A categoria deve ter no máximo 80 caracteres."]
                    });

                var updated = await categories.SetCategoryAsync(id, category, cancellationToken);
                return updated ? Results.NoContent() : Results.NotFound();
            })
            .WithName("SetTransactionCategory")
            .WithTags("Transactions")
            .WithSummary("Cria ou remove uma regra de categoria para o estabelecimento do lançamento.");

        return api;
    }
}
