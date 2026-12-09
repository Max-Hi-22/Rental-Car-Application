using CarRental.Api.Modules.Payment.Infrastructure;
using Xunit;

public class FakePaymentGatewayTests
{
    private readonly FakePaymentGateway _gateway = new("unit-test-key");
    private static readonly DateTimeOffset PaidAt = new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task VerifyCallbackAsync_WhenSignatureValid_ReturnsVerified()
    {
        var p = _gateway.BuildSignedCallback("REF1", 560_000, "SUCCESS", PaidAt);
        var r = await _gateway.VerifyCallbackAsync(p, CancellationToken.None);
        Assert.True(r.IsVerified);
        Assert.Equal(560_000, r.Amount);
    }

    [Fact]
    public async Task VerifyCallbackAsync_WhenAmountTampered_ReturnsNotVerified()
    {
        var p = new Dictionary<string, string>(_gateway.BuildSignedCallback("REF1", 560_000, "SUCCESS", PaidAt))
        {
            ["amount"] = "1"
        };
        var r = await _gateway.VerifyCallbackAsync(p, CancellationToken.None);
        Assert.False(r.IsVerified);
    }

    [Fact]
    public async Task VerifyCallbackAsync_WhenSignatureMissing_ReturnsNotVerified()
    {
        var r = await _gateway.VerifyCallbackAsync(
            new Dictionary<string, string> { ["ref"] = "REF1", ["amount"] = "100", ["status"] = "SUCCESS" },
            CancellationToken.None);
        Assert.False(r.IsVerified);
    }

    [Fact]
    public async Task RequestRefundAsync_WhenCalledTwiceSameReference_ReturnsSameResult()
    {
        var req = new CarRental.Api.Shared.Contracts.GatewayRefundRequest("RF1", "REF1", "G1", 100, 100, PaidAt, PaidAt);
        var a = await _gateway.RequestRefundAsync(req, CancellationToken.None);
        var b = await _gateway.RequestRefundAsync(req, CancellationToken.None);
        Assert.Equal(a, b);
    }
}