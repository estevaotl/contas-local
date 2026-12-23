using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace ContasLocal.Infrastructure.Integrations;

public sealed class PluggyApiClient(HttpClient httpClient)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<string> AuthenticateAsync(string clientId, string clientSecret, CancellationToken cancellationToken)
    {
        using var content = new StringContent(JsonSerializer.Serialize(new { clientId, clientSecret }), Encoding.UTF8, "application/json");
        using var response = await httpClient.PostAsync("auth", content, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw CreateRemoteException(response.StatusCode, "Pluggy authentication failed.");

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
        var apiKey = ReadString(document.RootElement, "apiKey");
        return !string.IsNullOrWhiteSpace(apiKey)
            ? apiKey
            : throw new InvalidOperationException("Pluggy authentication did not return an API key.");
    }

    public Task<IReadOnlyList<JsonElement>> GetAccountsAsync(string apiKey, string itemId, CancellationToken cancellationToken) =>
        GetCollectionAsync($"accounts?itemId={Uri.EscapeDataString(itemId)}", apiKey, cancellationToken);

    public async Task<IReadOnlyList<JsonElement>> GetBillsAsync(string apiKey, string accountId, CancellationToken cancellationToken)
    {
        var firstPage = await GetJsonAsync($"bills?accountId={Uri.EscapeDataString(accountId)}&page=1&pageSize=500", apiKey, cancellationToken);
        var rows = ReadResults(firstPage).ToList();
        var totalPages = ReadInt(firstPage, "totalPages", 1);
        for (var page = 2; page <= totalPages; page++)
        {
            var nextPage = await GetJsonAsync($"bills?accountId={Uri.EscapeDataString(accountId)}&page={page}&pageSize=500", apiKey, cancellationToken);
            rows.AddRange(ReadResults(nextPage));
        }
        return rows;
    }

    public async Task<IReadOnlyList<JsonElement>> GetTransactionsAsync(string apiKey, string accountId, CancellationToken cancellationToken)
    {
        var rows = new List<JsonElement>();
        // The cursor-paginated v2 endpoint always returns up to 500 records and
        // does not accept pageSize. Passing that legacy parameter produces HTTP 400.
        var path = $"v2/transactions?accountId={Uri.EscapeDataString(accountId)}";
        var visited = new HashSet<string>(StringComparer.Ordinal);
        while (!string.IsNullOrWhiteSpace(path))
        {
            if (!visited.Add(path))
                throw new InvalidOperationException("Pluggy returned a repeated transaction cursor.");
            var response = await GetJsonAsync(path, apiKey, cancellationToken);
            rows.AddRange(ReadResults(response));
            path = ReadString(response, "next") ?? string.Empty;
            if (Uri.TryCreate(path, UriKind.Absolute, out var absolute))
                path = absolute.PathAndQuery.TrimStart('/');
            else if (path.StartsWith("?", StringComparison.Ordinal))
                path = $"v2/transactions{path}";
            else
                path = path.TrimStart('/');
        }
        return rows;
    }

    private async Task<IReadOnlyList<JsonElement>> GetCollectionAsync(string path, string apiKey, CancellationToken cancellationToken)
    {
        var root = await GetJsonAsync(path, apiKey, cancellationToken);
        return ReadResults(root).ToArray();
    }

    private async Task<JsonElement> GetJsonAsync(string path, string apiKey, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < 4; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, path);
                request.Headers.Add("X-API-KEY", apiKey);
                using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
                if (IsTransient(response.StatusCode) && attempt < 3)
                {
                    await Task.Delay(TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt)), cancellationToken);
                    continue;
                }
                if (!response.IsSuccessStatusCode)
                    throw CreateRemoteException(response.StatusCode, "Pluggy data request failed.");

                await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
                using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
                return document.RootElement.Clone();
            }
            catch (HttpRequestException) when (attempt < 3)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt)), cancellationToken);
            }
        }

        throw new HttpRequestException("Pluggy request failed after the configured retries.");
    }

    private static bool IsTransient(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests || (int)statusCode >= 500;

    private static PluggyRemoteException CreateRemoteException(HttpStatusCode statusCode, string message) =>
        new(message, statusCode);

    private static IEnumerable<JsonElement> ReadResults(JsonElement root)
    {
        foreach (var property in new[] { "results", "data", "items" })
        {
            if (TryGetProperty(root, property, out var value) && value.ValueKind == JsonValueKind.Array)
                return value.EnumerateArray().Select(element => element.Clone()).ToArray();
        }
        return [];
    }

    internal static bool TryGetProperty(JsonElement element, string propertyName, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }
        value = default;
        return false;
    }

    internal static string? ReadString(JsonElement element, string propertyName) =>
        TryGetProperty(element, propertyName, out var property) && property.ValueKind == JsonValueKind.String
            ? property.GetString()
            : null;

    internal static int ReadInt(JsonElement element, string propertyName, int fallback) =>
        TryGetProperty(element, propertyName, out var property) && property.TryGetInt32(out var value) ? value : fallback;

    internal static decimal ReadDecimal(JsonElement element, string propertyName, decimal fallback = 0m) =>
        TryGetProperty(element, propertyName, out var property) && property.TryGetDecimal(out var value) ? value : fallback;
}

public sealed class PluggyRemoteException(string message, HttpStatusCode statusCode)
    : HttpRequestException(message, null, statusCode)
{
}
