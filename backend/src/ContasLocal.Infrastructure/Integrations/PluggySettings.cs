using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Configuration;

namespace ContasLocal.Infrastructure.Integrations;

public sealed record PluggyConnection(string Bank, string ItemId);

public sealed record PluggySettings(string ClientId, string ClientSecret, IReadOnlyList<PluggyConnection> Connections)
{
    public int MaxConnections { get; init; } = 5;
    public string? ValidationError { get; init; }
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret)
        && Connections.Count > 0
        && ValidationError is null;

    public string? ConfigurationError => string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret)
        ? "Credenciais da Pluggy não configuradas."
            : ValidationError ?? (Connections.Count == 0 ? "Nenhuma conexão Pluggy foi configurada." : null);

    public static PluggySettings FromConfiguration(IConfiguration configuration)
    {
        var clientId = configuration["PLUGGY_CLIENT_ID"] ?? string.Empty;
        var clientSecret = configuration["PLUGGY_CLIENT_SECRET"] ?? string.Empty;
        var connections = new List<PluggyConnection>();
        var rawConnections = configuration["PLUGGY_ITEMS_JSON"];
        string? validationError = null;

        if (!string.IsNullOrWhiteSpace(rawConnections))
        {
            try
            {
                using var document = JsonDocument.Parse(rawConnections);
                if (document.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var entry in document.RootElement.EnumerateArray())
                    {
                        var bank = PluggyApiClient.ReadString(entry, "bank")?.Trim();
                        var itemId = PluggyApiClient.ReadString(entry, "itemId")?.Trim();
                        if (!string.IsNullOrWhiteSpace(bank) && !string.IsNullOrWhiteSpace(itemId))
                            connections.Add(new PluggyConnection(bank, itemId));
                        else
                            validationError = "Cada conexão precisa informar bank e itemId.";
                    }
                }
                else
                    validationError = "PLUGGY_ITEMS_JSON precisa conter uma lista JSON.";
            }
            catch (JsonException)
            {
                validationError = "PLUGGY_ITEMS_JSON precisa conter um JSON válido.";
            }
        }

        var maxConnections = 5;
        var rawMaxConnections = configuration["PLUGGY_MAX_CONNECTIONS"];
        if (!string.IsNullOrWhiteSpace(rawMaxConnections)
            && (!int.TryParse(rawMaxConnections, CultureInfo.InvariantCulture, out maxConnections) || maxConnections < 1))
        {
            maxConnections = 5;
            validationError = "PLUGGY_MAX_CONNECTIONS precisa ser um inteiro positivo.";
        }

        if (connections.Count > maxConnections)
            validationError = $"A configuração informa {connections.Count} conexões, acima do limite configurado de {maxConnections}.";
        return new PluggySettings(clientId, clientSecret, connections)
        {
            MaxConnections = maxConnections,
            ValidationError = validationError
        };
    }
}
