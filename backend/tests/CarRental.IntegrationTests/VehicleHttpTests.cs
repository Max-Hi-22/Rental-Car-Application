using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CarRental.IntegrationTests;
public sealed class VehicleHttpTests(WebApplicationFactory<Program> factory):IClassFixture<WebApplicationFactory<Program>>
{
    private const string Id="00000000-0000-4000-8000-000000000001";
    [Theory]
    [InlineData("GET","/api/v1/owner/vehicles")]
    [InlineData("GET","/api/v1/admin/vehicles")]
    [InlineData("GET","/api/v1/owner/vehicles/"+Id)]
    [InlineData("POST","/api/v1/owner/vehicles")]
    [InlineData("PATCH","/api/v1/owner/vehicles/"+Id)]
    [InlineData("DELETE","/api/v1/owner/vehicles/"+Id)]
    [InlineData("POST","/api/v1/owner/vehicles/"+Id+"/submit-review")]
    [InlineData("POST","/api/v1/admin/vehicles/"+Id+"/review")]
    [InlineData("POST","/api/v1/admin/vehicles/"+Id+"/suspend")]
    [InlineData("POST","/api/v1/owner/vehicles/"+Id+"/images")]
    [InlineData("POST","/api/v1/owner/vehicles/"+Id+"/documents")]
    [InlineData("GET","/api/v1/owner/vehicles/"+Id+"/documents/"+Id+"/file")]
    [InlineData("GET","/api/v1/owner/vehicles/"+Id+"/images/"+Id+"/file")]
    [InlineData("POST","/api/v1/owner/vehicles/"+Id+"/unavailable-periods")]
    public async Task AnonymousCannotManageVehicles(string method,string path)
    {
        using var client=factory.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
        using var request=new HttpRequestMessage(new HttpMethod(method),path);
        if (method == "POST" && (path.EndsWith("/images") || path.EndsWith("/documents")))
        {
            var form = new MultipartFormDataContent();

            form.Add(
                new ByteArrayContent(new byte[] { 1, 2, 3 }),
                "file",
                "test.jpg"
            );

            if (path.EndsWith("/images"))
            {
                form.Add(new StringContent("true"), "isPrimary");
            }
            else
            {
                form.Add(new StringContent("REGISTRATION"), "documentType");
            }

            request.Content = form;
        }
        else if (method is "POST" or "PATCH")
        {
            request.Content = JsonContent.Create(new {});
        }
        using var response=await client.SendAsync(request);Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);
    }
    [Theory]
    [InlineData("/api/v1/owner/vehicles")]
    [InlineData("/api/v1/admin/vehicles")]
    [InlineData("/api/v1/owner/vehicles/"+Id+"/documents/"+Id+"/file")]
    public async Task RenterCannotManageVehicles(string path)
    {
        using var host=factory.WithWebHostBuilder(builder=>builder.ConfigureTestServices(services=>services.AddAuthentication(o=>{
            o.DefaultScheme="VehicleTest";o.DefaultAuthenticateScheme="VehicleTest";o.DefaultChallengeScheme="VehicleTest";o.DefaultForbidScheme="VehicleTest";
        }).AddScheme<AuthenticationSchemeOptions,BookingRoleHttpTests.RenterHandler>("VehicleTest",_=>{})));
        using var client=host.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
        using var response=await client.GetAsync(path);Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);
    }
}
