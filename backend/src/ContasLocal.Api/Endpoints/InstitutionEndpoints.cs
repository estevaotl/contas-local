using ContasLocal.Application.Institutions;

namespace ContasLocal.Api.Endpoints;

public static class InstitutionEndpoints
{
    public static RouteGroupBuilder MapInstitutionEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/institutions", async (
                IInstitutionQuery institutions,
                CancellationToken cancellationToken) =>
                Results.Ok(await institutions.GetAllAsync(cancellationToken)))
            .WithName("GetInstitutions")
            .WithTags("Institutions")
            .WithSummary("Retorna as instituições e contas bancárias armazenadas localmente.");

        return api;
    }
}
