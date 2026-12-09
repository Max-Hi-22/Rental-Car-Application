using System.Text.Json;
using CarRental.Api.Modules.Payment.Application;
using Microsoft.AspNetCore.Mvc;

namespace CarRental.Api.Modules.Payment.Api;

[ApiController]
[Route("api/v1/payments/vnpay")]
public sealed class PaymentCallbackController(
    PaymentGatewayResultService results,
    IConfiguration configuration) : ControllerBase
{
    // Server-to-server notification. The gateway expects RspCode and Message, not the JSON envelope.
    [HttpGet("ipn")]
    public async Task<IActionResult> Ipn(CancellationToken cancellationToken)
    {
        try
        {
            var outcome = await results.ProcessCallbackAsync(ReadParameters(), cancellationToken);
            var (code, message) = outcome.Code switch
            {
                PaymentGatewayResultService.NotVerified => ("97", "Invalid signature"),
                PaymentGatewayResultService.SessionNotFound => ("01", "Order not found"),
                PaymentGatewayResultService.AmountMismatch => ("04", "invalid amount"),
                PaymentGatewayResultService.Duplicate => ("02", "Order already confirmed"),
                PaymentGatewayResultService.Unsupported => ("99", "Unknown error"),
                _ => ("00", "Confirm Success")
            };
            return Ok(new Dictionary<string, string> { ["RspCode"] = code, ["Message"] = message });
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // 99 makes the gateway retry later.
            return Ok(new Dictionary<string, string> { ["RspCode"] = "99", ["Message"] = "Unknown error" });
        }
    }

    // Browser redirect. Uses the same processor, then shows the authoritative status in the frontend.
    [HttpGet("return")]
    public async Task<IActionResult> Return(CancellationToken cancellationToken)
    {
        var parameters = ReadParameters();
        await results.ProcessCallbackAsync(parameters, cancellationToken);

        var frontend = configuration["Frontend:BaseUrl"] ?? "https://localhost:5173";
        var reference = parameters.GetValueOrDefault("vnp_TxnRef") ?? string.Empty;
        var target = Guid.TryParseExact(reference, "N", out var sessionId)
            ? $"{frontend}/payment/result?sessionId={sessionId:D}"
            : $"{frontend}/payment/result";
        return Redirect(target);
    }

    private Dictionary<string, string> ReadParameters()
        => Request.Query
            .Where(q => q.Key.StartsWith("vnp_", StringComparison.Ordinal))
            .ToDictionary(q => q.Key, q => q.Value.ToString(), StringComparer.Ordinal);
}