using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.Options;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class VnPayGateway(IOptions<VnPayOptions> options) : IPaymentGateway
{
    private const string DateFormat = "yyyyMMddHHmmss";
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private readonly VnPayOptions _options = options.Value;

    public Task<GatewaySessionResult> CreateSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();

        var now = DateTimeOffset.UtcNow.ToOffset(VietnamOffset);
        var parameters = new SortedDictionary<string, string>(StringComparer.Ordinal)
        {
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "pay",
            ["vnp_TmnCode"] = _options.TmnCode,
            // The gateway expects the amount multiplied by 100.
            ["vnp_Amount"] = checked(request.Amount * 100).ToString(CultureInfo.InvariantCulture),
            ["vnp_CreateDate"] = now.ToString(DateFormat, CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = "VND",
            ["vnp_IpAddr"] = request.ClientIp,
            ["vnp_Locale"] = "vn",
            ["vnp_OrderInfo"] = "Thanh toan thue xe " + request.MerchantReference,
            ["vnp_OrderType"] = "other",
            ["vnp_ReturnUrl"] = request.ReturnUrl,
            ["vnp_ExpireDate"] = request.ExpiresAt.ToOffset(VietnamOffset).ToString(DateFormat, CultureInfo.InvariantCulture),
            ["vnp_TxnRef"] = request.MerchantReference
        };

        var query = BuildQuery(parameters);
        var url = $"{_options.PaymentUrl}?{query}&vnp_SecureHash={Sign(query)}";
        return Task.FromResult(new GatewaySessionResult(request.MerchantReference, url));
    }

    public Task<GatewayTransactionResult> VerifyCallbackAsync(IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        EnsureConfigured();

        var reference = parameters.GetValueOrDefault("vnp_TxnRef") ?? string.Empty;
        var received = parameters.GetValueOrDefault("vnp_SecureHash");
        if (string.IsNullOrEmpty(received))
        {
            return Task.FromResult(NotVerified(reference));
        }

        var signed = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in parameters)
        {
            if (key.StartsWith("vnp_", StringComparison.Ordinal)
                && key != "vnp_SecureHash" && key != "vnp_SecureHashType")
            {
                signed[key] = value;
            }
        }

        var expected = Sign(BuildQuery(signed));
        var signatureValid = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(received.ToLowerInvariant()));

        if (!signatureValid
            || signed.GetValueOrDefault("vnp_TmnCode") != _options.TmnCode
            || !long.TryParse(signed.GetValueOrDefault("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var rawAmount)
            || rawAmount % 100 != 0)
        {
            return Task.FromResult(NotVerified(reference));
        }

        var responseCode = signed.GetValueOrDefault("vnp_ResponseCode");
        var transactionStatus = signed.GetValueOrDefault("vnp_TransactionStatus");
        var status = responseCode == "00" && transactionStatus == "00"
            ? "SUCCESS"
            // 01 = not completed, 04 = reversed transaction: outcome must be reconciled.
            : transactionStatus is "01" or "04" ? "UNKNOWN" : "FAILED";

        DateTimeOffset? paidAt = null;
        if (DateTime.TryParseExact(signed.GetValueOrDefault("vnp_PayDate"), DateFormat,
                CultureInfo.InvariantCulture, DateTimeStyles.None, out var payDate))
        {
            paidAt = new DateTimeOffset(payDate, VietnamOffset);
        }

        return Task.FromResult(new GatewayTransactionResult(
            reference, signed.GetValueOrDefault("vnp_TransactionNo"), rawAmount / 100, status, paidAt, true));
    }

    // Query and refund endpoints are added after the provider documentation is reviewed.
    public Task<GatewayTransactionResult> QueryTransactionAsync(string merchantReference, CancellationToken cancellationToken)
        => throw new PaymentException("GATEWAY_UNAVAILABLE", 503);

    public Task<GatewayRefundResult> RequestRefundAsync(GatewayRefundRequest request, CancellationToken cancellationToken)
        => throw new PaymentException("GATEWAY_UNAVAILABLE", 503);

    public Task<GatewayRefundResult> QueryRefundAsync(string refundReference, CancellationToken cancellationToken)
        => throw new PaymentException("GATEWAY_UNAVAILABLE", 503);

    private void EnsureConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.TmnCode)
            || string.IsNullOrWhiteSpace(_options.HashSecret)
            || string.IsNullOrWhiteSpace(_options.PaymentUrl))
        {
            throw new PaymentException("PROVIDER_NOT_CONFIGURED", 503);
        }
    }

    private static GatewayTransactionResult NotVerified(string reference)
        => new(reference, null, 0, "FAILED", null, false);

    private static string BuildQuery(SortedDictionary<string, string> parameters)
        => string.Join("&", parameters.Select(p => $"{WebUtility.UrlEncode(p.Key)}={WebUtility.UrlEncode(p.Value)}"));

    private string Sign(string data)
        => Convert.ToHexStringLower(HMACSHA512.HashData(Encoding.UTF8.GetBytes(_options.HashSecret), Encoding.UTF8.GetBytes(data)));
}