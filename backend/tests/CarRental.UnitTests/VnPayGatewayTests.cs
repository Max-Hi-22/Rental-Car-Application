using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Modules.Payment.Infrastructure;
using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.Options;
using Xunit;

public class VnPayGatewayTests
{
    private const string Secret = "TESTSECRETKEY";
    private const string Tmn = "TESTTMN1";

private static VnPayGateway Create(string secret = Secret)
        => new(Options.Create(new VnPayOptions
        {
            TmnCode = Tmn,
            HashSecret = secret,
            PaymentUrl = "https://sandbox.example/vpcpay.html"
        }), new HttpClient());

    private static string Hash(IEnumerable<KeyValuePair<string, string>> items)
    {
        var data = string.Join("&", items.OrderBy(i => i.Key, StringComparer.Ordinal)
            .Select(i => $"{WebUtility.UrlEncode(i.Key)}={WebUtility.UrlEncode(i.Value)}"));
        return Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(data)));
    }

    private static Dictionary<string, string> SignedCallback(string reference, long amountVnd, string code, string status)
    {
        var p = new Dictionary<string, string>
        {
            ["vnp_TmnCode"] = Tmn,
            ["vnp_Amount"] = (amountVnd * 100).ToString(CultureInfo.InvariantCulture),
            ["vnp_TxnRef"] = reference,
            ["vnp_TransactionNo"] = "14226112",
            ["vnp_ResponseCode"] = code,
            ["vnp_TransactionStatus"] = status,
            ["vnp_PayDate"] = "20261215080000",
            ["vnp_OrderInfo"] = "Thanh toan thue xe"
        };
        p["vnp_SecureHash"] = Hash(p);
        return p;
    }

    [Fact]
    public async Task CreateSessionAsync_WhenConfigured_BuildsSignedUrlWithAmountTimes100()
    {
        var request = new GatewaySessionRequest("REF123", 560_000, DateTimeOffset.UtcNow.AddMinutes(15),
            "https://localhost:5173/payment/result", "127.0.0.1");

        var result = await Create().CreateSessionAsync(request, CancellationToken.None);

        var query = HttpUtility.ParseQueryString(new Uri(result.CheckoutUrl).Query);
        Assert.Equal("56000000", query["vnp_Amount"]);
        Assert.Equal("REF123", query["vnp_TxnRef"]);
        var pairs = query.AllKeys.Where(k => k != "vnp_SecureHash").Select(k => new KeyValuePair<string, string>(k!, query[k]!));
        Assert.Equal(Hash(pairs), query["vnp_SecureHash"]);
    }

    [Fact]
    public async Task CreateSessionAsync_WhenNotConfigured_ThrowsProviderNotConfigured()
    {
        var gateway = new VnPayGateway(Options.Create(new VnPayOptions()), new HttpClient());
        var request = new GatewaySessionRequest("REF1", 100_000, DateTimeOffset.UtcNow, "https://x.test/r", "127.0.0.1");

        var ex = await Assert.ThrowsAsync<PaymentException>(() => gateway.CreateSessionAsync(request, CancellationToken.None));
        Assert.Equal("PROVIDER_NOT_CONFIGURED", ex.Code);
        Assert.Equal(503, ex.Status);
    }

    [Fact]
    public async Task VerifyCallbackAsync_WhenSuccessAndSignatureValid_ReturnsSuccess()
    {
        var r = await Create().VerifyCallbackAsync(SignedCallback("REF1", 560_000, "00", "00"), CancellationToken.None);

        Assert.True(r.IsVerified);
        Assert.Equal("SUCCESS", r.Status);
        Assert.Equal(560_000, r.Amount);
        Assert.Equal(new DateTimeOffset(2026, 12, 15, 8, 0, 0, TimeSpan.FromHours(7)), r.GatewayPaidAt);
    }

    [Fact]
    public async Task VerifyCallbackAsync_WhenAmountTampered_IsNotVerified()
    {
        var p = SignedCallback("REF1", 560_000, "00", "00");
        p["vnp_Amount"] = "100";

        var r = await Create().VerifyCallbackAsync(p, CancellationToken.None);

        Assert.False(r.IsVerified);
    }

    [Fact]
    public async Task VerifyCallbackAsync_WhenSignedWithOtherSecret_IsNotVerified()
    {
        var r = await Create("OTHERSECRET").VerifyCallbackAsync(SignedCallback("REF1", 560_000, "00", "00"), CancellationToken.None);

        Assert.False(r.IsVerified);
    }

    [Fact]
    public async Task VerifyCallbackAsync_WhenCustomerCancelled_ReturnsFailed()
    {
        var r = await Create().VerifyCallbackAsync(SignedCallback("REF1", 560_000, "24", "02"), CancellationToken.None);

        Assert.True(r.IsVerified);
        Assert.Equal("FAILED", r.Status);
    }
}