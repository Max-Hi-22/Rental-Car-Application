using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using CarRental.Api.Shared.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace CarRental.IntegrationTests;

public sealed class BookingRoleHttpTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> factory;
    private const string Id = "00000000-0000-4000-8000-000000000001";
    public BookingRoleHttpTests(WebApplicationFactory<Program> factory) => this.factory = factory;

    [Theory]
    [InlineData("/api/v1/admin/bookings", false)]
    [InlineData("/api/v1/owner/bookings/" + Id + "/complete", true)]
    [InlineData("/api/v1/owner/statistics/revenue", false)]
    [InlineData("/api/v1/admin/statistics/revenue", false)]
    [InlineData("/api/v1/admin/statistics/bookings", false)]
    [InlineData("/api/v1/owner/statistics/bookings", false)]
    [InlineData("/api/v1/owner/statistics/bookings/export", false)]
    [InlineData("/api/v1/admin/statistics/options", false)]
    [InlineData("/api/v1/admin/booking-exceptions", false)]
    [InlineData("/api/v1/admin/booking-exceptions/" + Id + "/release-safety-block", true)]
    [InlineData("/api/v1/admin/reviews", false)]
    [InlineData("/api/v1/owner/bookings/" + Id + "/accept", true)]
    public async Task RenterCannotAccessPrivilegedEndpoints(string path, bool post)
    {
        using var testHost = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddAuthentication(options =>
            {
                options.DefaultScheme = "BookingTest";
                options.DefaultAuthenticateScheme = "BookingTest";
                options.DefaultChallengeScheme = "BookingTest";
                options.DefaultForbidScheme = "BookingTest";
            }).AddScheme<AuthenticationSchemeOptions, RenterHandler>("BookingTest", _ => { })));
        using var client = testHost.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        using var response = post ? await client.PostAsJsonAsync(path, new { }) : await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
    public sealed class RenterHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
    {
        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            var identity = new ClaimsIdentity([new Claim(AuthClaimNames.AccountId, Id), new Claim(ClaimTypes.Role, RoleNames.Renter)], Scheme.Name);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
        }
    }
}
