using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CarRental.IntegrationTests;

// HTTP pipeline smoke tests only; no real SQL connection or booking operation.
public sealed class HealthApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;

    public HealthApiTests(WebApplicationFactory<Program> factory)
    {
        client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    [Fact]
    public async Task Get_WhenHealthEndpointIsCalled_ReturnsStandardEnvelope()
    {
        using var response = await client.GetAsync("/api/v1/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = json.RootElement;
        Assert.True(root.GetProperty("success").GetBoolean());
        Assert.Equal("CarRental.Api", root.GetProperty("data").GetProperty("service").GetString());
        Assert.Equal("Healthy", root.GetProperty("data").GetProperty("status").GetString());
        Assert.Equal(0, root.GetProperty("errors").GetArrayLength());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Get_WhenRemovedWeatherEndpointIsCalled_ReturnsNotFound()
    {
        using var response = await client.GetAsync("/weatherforecast");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
