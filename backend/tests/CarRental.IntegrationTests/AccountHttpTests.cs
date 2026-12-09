using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
namespace CarRental.IntegrationTests;
public sealed class AccountHttpTests(WebApplicationFactory<Program> factory):IClassFixture<WebApplicationFactory<Program>>
{
    private HttpClient Client()=>factory.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
    [Theory]
    [InlineData("/api/v1/account/me")][InlineData("/api/v1/account/identity-documents")][InlineData("/api/v1/account/owner-applications/current")][InlineData("/api/v1/admin/accounts")][InlineData("/api/v1/admin/identity-documents")][InlineData("/api/v1/admin/owner-applications")][InlineData("/api/v1/notifications")]
    public async Task ProtectedEndpointRequiresAuthentication(string path){using var client=Client();using var response=await client.GetAsync(path);Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);}
    [Fact] public async Task RefreshRejectsMissingCsrfBeforeDatabase(){using var client=Client();using var response=await client.PostAsync("/api/v1/auth/refresh",null);Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);}
    [Fact] public async Task LoginRejectsMissingCsrfBeforeDatabase(){using var client=Client();using var response=await client.PostAsJsonAsync("/api/v1/auth/login",new{email="demo@example.test",password="demo1234"});Assert.Equal(HttpStatusCode.Forbidden,response.StatusCode);}
    [Fact] public async Task CsrfProvidesRequestTokenAndSecureCookie(){using var client=Client();using var response=await client.GetAsync("/api/v1/auth/csrf");Assert.Equal(HttpStatusCode.OK,response.StatusCode);var body=await response.Content.ReadAsStringAsync();Assert.Contains("requestToken",body);Assert.Contains(response.Headers.GetValues("Set-Cookie"),x=>x.Contains("__Host-CarRentalCsrf")&&x.Contains("secure",StringComparison.OrdinalIgnoreCase)&&x.Contains("httponly",StringComparison.OrdinalIgnoreCase));}
    [Fact] public async Task VerifyEmailRejectsMalformedCodeBeforeDatabase(){using var client=Client();using var response=await client.PostAsJsonAsync("/api/v1/auth/verify-email",new{email="demo@example.test",code="12345"});Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);Assert.Contains("TOKEN_INVALID_OR_EXPIRED",await response.Content.ReadAsStringAsync());}
    [Fact] public async Task VerifyEmailRejectsOldTokenOnlyPayload(){using var client=Client();using var response=await client.PostAsJsonAsync("/api/v1/auth/verify-email",new{token=new string('a',64)});Assert.Equal(HttpStatusCode.BadRequest,response.StatusCode);}
    [Fact] public async Task ChangeEmailConfirmationRequiresAuthentication(){using var client=Client();using var response=await client.PostAsJsonAsync("/api/v1/account/email-change/confirm",new{code="123456"});Assert.Equal(HttpStatusCode.Unauthorized,response.StatusCode);}
}
