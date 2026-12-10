using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CarRental.IntegrationTests;

// Smoke tests for authorization middleware, not proof of resource ownership or database behavior.
public sealed class BookingHttpTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient client;
    private const string Id = "00000000-0000-4000-8000-000000000001";
    public BookingHttpTests(WebApplicationFactory<Program> factory) => client = factory.CreateClient(new WebApplicationFactoryClientOptions
    { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });

    [Theory]
    [InlineData("/api/v1/bookings/my")]
    [InlineData("/api/v1/owner/statistics/revenue")]
    [InlineData("/api/v1/admin/statistics/revenue")]
    [InlineData("/api/v1/owner/statistics/bookings")]
    [InlineData("/api/v1/admin/statistics/overview")]
    [InlineData("/api/v1/admin/statistics/bookings/export")]
    [InlineData("/api/v1/bookings/" + Id)]
    [InlineData("/api/v1/owner/bookings")]
    [InlineData("/api/v1/admin/bookings")]
    [InlineData("/api/v1/admin/booking-exceptions")]
    [InlineData("/api/v1/admin/reviews")]
    [InlineData("/api/v1/bookings/" + Id + "/cancellation-estimate")]
    [InlineData("/api/v1/bookings/" + Id + "/exceptions")]
    [InlineData("/api/v1/bookings/" + Id + "/review")]
    [InlineData("/api/v1/owner/promotions/" + Id + "/redemptions")]
    [InlineData("/api/v1/admin/promotions/" + Id + "/redemptions")]
    public async Task Anonymous_Read_ReturnsUnauthorized(string path)
    { using var response = await client.GetAsync(path); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }

    [Theory]
    [InlineData("/api/v1/bookings/quotes")]
    [InlineData("/api/v1/owner/bookings/" + Id + "/complete")]
    [InlineData("/api/v1/bookings")]
    [InlineData("/api/v1/owner/bookings/" + Id + "/accept")]
    [InlineData("/api/v1/owner/bookings/" + Id + "/reject")]
    [InlineData("/api/v1/bookings/" + Id + "/cancel")]
    [InlineData("/api/v1/admin/booking-exceptions/" + Id + "/resolve")]
    [InlineData("/api/v1/admin/booking-exceptions/" + Id + "/release-safety-block")]
    [InlineData("/api/v1/admin/reviews/" + Id + "/hide")]
    public async Task Anonymous_Write_ReturnsUnauthorized(string path)
    { using var response = await client.PostAsJsonAsync(path, new { }); Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode); }
}
