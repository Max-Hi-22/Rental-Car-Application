using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CarRental.Api.Modules.Payment.Infrastructure;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Errors;
using Microsoft.Extensions.Options;
using Xunit;

public class VnPayGatewayQueryRefundTests
{
    private const string Secret = "TESTSECRETKEY";
    private static readonly DateTimeOffset Created = new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return respond(request);
        }
    }

    private static VnPayGateway Create(StubHandler handler)
        => new(Options.Create(new VnPayOptions
        {
            TmnCode = "TESTTMN1",
            HashSecret = Secret,
            PaymentUrl = "https://sandbox.example/vpcpay.html",
            ApiUrl = "https://sandbox.example/api/transaction"
        }), new HttpClient(handler));

    private static string[] QueryFields =>
    [
        "vnp_ResponseId", "vnp_Command", "vnp_ResponseCode", "vnp_Message", "vnp_TmnCode",
        "vnp_TxnRef", "vnp_Amount", "vnp_BankCode", "vnp_PayDate", "vnp_TransactionNo",
        "vnp_TransactionType", "vnp_TransactionStatus", "vnp_OrderInfo",
        "vnp_PromotionCode", "vnp_PromotionAmount"
    ];

    private static string[] RefundFields => QueryFields.Take(13).ToArray();

    private static HttpResponseMessage Signed(Dictionary<string, string> fields, string[] order)
    {
        var data = string.Join("|", order.Select(f => fields.GetValueOrDefault(f) ?? string.Empty));
        fields["vnp_SecureHash"] = Convert.ToHexStringLower(
            HMACSHA512.HashData(Encoding.UTF8.GetBytes(Secret), Encoding.UTF8.GetBytes(data)));
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(fields) };
    }

    [Fact]
    public async Task QueryTransactionAsync_WhenPaid_ReturnsSuccessWithAmountAndTime()
    {
        var handler = new StubHandler(_ => Signed(new Dictionary<string, string>
        {
            ["vnp_ResponseId"] = "1", ["vnp_Command"] = "querydr", ["vnp_ResponseCode"] = "00",
            ["vnp_Message"] = "OK", ["vnp_TmnCode"] = "TESTTMN1", ["vnp_TxnRef"] = "REF1",
            ["vnp_Amount"] = "56000000", ["vnp_PayDate"] = "20261215080000",
            ["vnp_TransactionNo"] = "14226112", ["vnp_TransactionType"] = "01",
            ["vnp_TransactionStatus"] = "00", ["vnp_OrderInfo"] = "Query REF1"
        }, QueryFields));

        var r = await Create(handler).QueryTransactionAsync("REF1", Created, CancellationToken.None);

        Assert.True(r.IsVerified);
        Assert.Equal("SUCCESS", r.Status);
        Assert.Equal(560_000, r.Amount);
        Assert.Equal("14226112", r.GatewayReference);
        Assert.Contains("\"vnp_Command\":\"querydr\"", handler.LastBody);
        Assert.Contains("\"vnp_TransactionDate\":\"20261215080000\"", handler.LastBody);
    }

    [Fact]
    public async Task QueryTransactionAsync_WhenProviderReportsNotFound_ReturnsNotFound()
    {
        var handler = new StubHandler(_ => Signed(new Dictionary<string, string>
        {
            ["vnp_ResponseId"] = "1", ["vnp_Command"] = "querydr", ["vnp_ResponseCode"] = "91",
            ["vnp_Message"] = "Not found", ["vnp_TmnCode"] = "TESTTMN1", ["vnp_TxnRef"] = "REF1"
        }, QueryFields));

        var r = await Create(handler).QueryTransactionAsync("REF1", Created, CancellationToken.None);

        Assert.True(r.IsVerified);
        Assert.Equal("NOT_FOUND", r.Status);
    }

    [Fact]
    public async Task QueryTransactionAsync_WhenSignatureInvalid_IsNotVerified()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new Dictionary<string, string>
            {
                ["vnp_ResponseCode"] = "00", ["vnp_TransactionStatus"] = "00", ["vnp_SecureHash"] = "bad"
            })
        });

        var r = await Create(handler).QueryTransactionAsync("REF1", Created, CancellationToken.None);

        Assert.False(r.IsVerified);
        Assert.Equal("UNKNOWN", r.Status);
    }

    [Fact]
    public async Task QueryTransactionAsync_WhenProviderUnreachable_ThrowsGatewayUnavailable()
    {
        var handler = new StubHandler(_ => throw new HttpRequestException("down"));

        var ex = await Assert.ThrowsAsync<BusinessException>(
            () => Create(handler).QueryTransactionAsync("REF1", Created, CancellationToken.None));

        Assert.Equal("GATEWAY_UNAVAILABLE", ex.Code);
        Assert.Equal(503, ex.Status);
    }

    [Theory]
    [InlineData("00", "00", "SUCCESS")]
    [InlineData("00", "05", "PENDING")]
    [InlineData("94", "", "PENDING")]
    [InlineData("95", "", "FAILED")]
    public async Task RequestRefundAsync_WhenProviderResponds_MapsStatus(string code, string txStatus, string expected)
    {
        var handler = new StubHandler(_ => Signed(new Dictionary<string, string>
        {
            ["vnp_ResponseId"] = "1", ["vnp_Command"] = "refund", ["vnp_ResponseCode"] = code,
            ["vnp_Message"] = "x", ["vnp_TmnCode"] = "TESTTMN1", ["vnp_TxnRef"] = "REF1",
            ["vnp_Amount"] = "30000000", ["vnp_PayDate"] = "20261215090000",
            ["vnp_TransactionNo"] = "999", ["vnp_TransactionType"] = "03",
            ["vnp_TransactionStatus"] = txStatus, ["vnp_OrderInfo"] = "Refund REF1"
        }, RefundFields));

        var request = new GatewayRefundRequest("RF1", "REF1", "14226112", 300_000, 600_000, Created, Created);
        var r = await Create(handler).RequestRefundAsync(request, CancellationToken.None);

        Assert.True(r.IsVerified);
        Assert.Equal(expected, r.Status);
        Assert.Contains("\"vnp_TransactionType\":\"03\"", handler.LastBody);
        Assert.Contains("\"vnp_Amount\":\"30000000\"", handler.LastBody);
    }
}