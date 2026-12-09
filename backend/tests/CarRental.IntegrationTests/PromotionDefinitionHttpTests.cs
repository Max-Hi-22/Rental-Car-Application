using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CarRental.IntegrationTests;

public sealed class PromotionDefinitionHttpTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private const string Id = "00000000-0000-4000-8000-000000000001";
    [Theory]
    [InlineData("GET", "/api/v1/owner/promotions")]
    [InlineData("GET", "/api/v1/owner/promotions/" + Id)]
    [InlineData("POST", "/api/v1/owner/promotions")]
    [InlineData("PATCH", "/api/v1/owner/promotions/" + Id)]
    [InlineData("POST", "/api/v1/owner/promotions/" + Id + "/activate")]
    [InlineData("POST", "/api/v1/owner/promotions/" + Id + "/deactivate")]
    [InlineData("DELETE", "/api/v1/owner/promotions/" + Id)]
    [InlineData("GET", "/api/v1/admin/promotions")]
    [InlineData("GET", "/api/v1/admin/promotions/" + Id)]
    [InlineData("POST", "/api/v1/admin/promotions")]
    [InlineData("PATCH", "/api/v1/admin/promotions/" + Id)]
    [InlineData("POST", "/api/v1/admin/promotions/" + Id + "/activate")]
    [InlineData("POST", "/api/v1/admin/promotions/" + Id + "/deactivate")]
    [InlineData("DELETE", "/api/v1/admin/promotions/" + Id)]
    [InlineData("POST", "/api/v1/admin/promotions/" + Id + "/suspend")]
    [InlineData("POST", "/api/v1/admin/promotions/" + Id + "/reinstate")]
    public async Task AnonymousCannotManagePromotions(string method, string path)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method is "POST" or "PATCH") request.Content = JsonContent.Create(new { });
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/v1/admin/promotions")]
    [InlineData("/api/v1/owner/promotions")]
    public async Task RenterCannotManagePromotions(string path)
    {
        using var host = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddAuthentication(o => { o.DefaultScheme = "PromotionTest"; o.DefaultAuthenticateScheme = "PromotionTest"; o.DefaultChallengeScheme = "PromotionTest"; o.DefaultForbidScheme = "PromotionTest"; })
                .AddScheme<AuthenticationSchemeOptions, BookingRoleHttpTests.RenterHandler>("PromotionTest", _ => { })));
        using var client = host.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
