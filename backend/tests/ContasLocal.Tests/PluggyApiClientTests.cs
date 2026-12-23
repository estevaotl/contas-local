using System.Net;
using System.Text;
using ContasLocal.Infrastructure.Integrations;

namespace ContasLocal.Tests;

public sealed class PluggyApiClientTests
{
    [Fact]
    public async Task GetTransactionsAsync_UsesCursorEndpointWithoutPageSize()
    {
        var handler = new RecordingHandler();
        using var httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://api.pluggy.ai/")
        };
        var client = new PluggyApiClient(httpClient);

        var transactions = await client.GetTransactionsAsync("test-api-key", "account-123", CancellationToken.None);

        Assert.Empty(transactions);
        var request = Assert.Single(handler.Requests);
        Assert.Equal("/v2/transactions", request.AbsolutePath);
        Assert.Equal("accountId=account-123", request.Query.TrimStart('?'));
        Assert.DoesNotContain("pageSize", request.Query, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"next\":null,\"results\":[]}", Encoding.UTF8, "application/json")
            });
        }
    }
}
