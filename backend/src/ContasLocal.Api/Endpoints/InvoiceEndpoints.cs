using ContasLocal.Application.Invoices;
using Microsoft.AspNetCore.Mvc;

namespace ContasLocal.Api.Endpoints;

public static class InvoiceEndpoints
{
    public static RouteGroupBuilder MapInvoiceEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/invoices", async (
                [FromQuery] string month,
                [FromQuery] int? accountId,
                IInvoiceQuery invoices,
                CancellationToken cancellationToken) =>
                Results.Ok(await invoices.GetMonthAsync(month, accountId, cancellationToken)))
            .WithName("GetInvoicesByMonth")
            .WithTags("Invoices")
            .WithSummary("Retorna faturas e lançamentos de cartão de um mês.");

        api.MapGet("/installment-purchases", async (
                IInstallmentPurchaseQuery installments,
                CancellationToken cancellationToken) =>
                Results.Ok(await installments.GetAllAsync(cancellationToken)))
            .WithName("GetInstallmentPurchases")
            .WithTags("Invoices")
            .WithSummary("Retorna compras parceladas com progresso e saldo estimado.");

        return api;
    }
}
