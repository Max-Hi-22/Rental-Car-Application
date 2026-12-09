using System.Text.Json;
using CarRental.Api.Shared.Errors;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;

namespace CarRental.IntegrationTests;

public sealed class SharedBusinessExceptionHttpTests
{
    private sealed class OtherModuleException(string code, int status) : BusinessException(code, status);

    [Theory]
    [InlineData(409, "QUOTE_EXPIRED", "QUOTE_EXPIRED")]
    [InlineData(409, "PROMOTION_QUOTE_CHANGED", "PROMOTION_CHANGED")]
    [InlineData(409, "REQUEST_IN_PROGRESS", "REQUEST_PROCESSING")]
    [InlineData(409, "IDEMPOTENCY_PAYLOAD_MISMATCH", "IDEMPOTENCY_CONFLICT")]
    [InlineData(404, "RESOURCE_NOT_FOUND", "RESOURCE_NOT_FOUND")]
    [InlineData(503, "DEPENDENCY_UNAVAILABLE", "DEPENDENCY_UNAVAILABLE")]
    [InlineData(500, "sensitive-internal-detail", "UNEXPECTED_ERROR")]
    public async Task Middleware_MapsCrossModuleErrorsAndSanitizesUnexpectedErrors(int status, string code, string expected)
    {
        using var server = new TestServer(new WebHostBuilder().Configure(app =>
        {
            app.UseExceptionHandler(GlobalExceptionHandler.CreateOptions());
            app.Run(_ => Task.FromException(status == 500
                ? new InvalidOperationException(code)
                : new OtherModuleException(code, status)));
        }));
        using var client = server.CreateClient();
        using var response = await client.GetAsync("/failure");
        Assert.Equal(status, (int)response.StatusCode);
        var content = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(content);
        var body = json.RootElement;
        Assert.False(body.GetProperty("success").GetBoolean());
        Assert.Equal(expected, body.GetProperty("errors")[0].GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
        Assert.DoesNotContain("sensitive-internal-detail", content);
    }
}
