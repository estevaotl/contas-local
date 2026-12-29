using ContasLocal.Infrastructure.Integrations;

namespace ContasLocal.Api.Endpoints;

public static class IntegrationEndpoints
{
    public static RouteGroupBuilder MapIntegrationEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/integrations/pluggy/status", (
                PluggySettings settings,
                IConfiguration configuration) => Results.Ok(new
                {
                    demoMode = configuration.GetValue<bool>("DEMO_DATA_ENABLED"),
                    configured = settings.IsConfigured,
                    credentialConfigured = !string.IsNullOrWhiteSpace(settings.ClientId)
                        && !string.IsNullOrWhiteSpace(settings.ClientSecret),
                    connections = settings.Connections.Count,
                    maxConnections = settings.MaxConnections,
                    error = settings.ConfigurationError
                }))
            .WithName("GetPluggyStatus")
            .WithTags("Integrations");

        return api;
    }
}
