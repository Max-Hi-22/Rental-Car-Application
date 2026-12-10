using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using CarRental.Api.Modules.Payment.Application;
using CarRental.Api.Shared.Contracts;
using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;
using CarRental.Api.Shared.Errors;

namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class VnPayGateway(IOptions<VnPayOptions> options, HttpClient http) : IPaymentGateway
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
            ["vnp_BankCode"] = "NCB",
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

        private const string DefaultIp = "127.0.0.1";

    private static readonly string[] QueryResponseFields =
    [
        "vnp_ResponseId", "vnp_Command", "vnp_ResponseCode", "vnp_Message", "vnp_TmnCode",
        "vnp_TxnRef", "vnp_Amount", "vnp_BankCode", "vnp_PayDate", "vnp_TransactionNo",
        "vnp_TransactionType", "vnp_TransactionStatus", "vnp_OrderInfo",
        "vnp_PromotionCode", "vnp_PromotionAmount"
    ];

    private static readonly string[] RefundResponseFields =
    [
        "vnp_ResponseId", "vnp_Command", "vnp_ResponseCode", "vnp_Message", "vnp_TmnCode",
        "vnp_TxnRef", "vnp_Amount", "vnp_BankCode", "vnp_PayDate", "vnp_TransactionNo",
        "vnp_TransactionType", "vnp_TransactionStatus", "vnp_OrderInfo"
    ];

    public async Task<GatewayTransactionResult> QueryTransactionAsync(
        string merchantReference, DateTimeOffset sessionCreatedAt, CancellationToken cancellationToken)
    {
        EnsureConfigured();

        var requestId = Guid.NewGuid().ToString("N");
        var createDate = Format(DateTimeOffset.UtcNow);
        var transactionDate = Format(sessionCreatedAt);
        var orderInfo = "Query " + merchantReference;

        var body = new Dictionary<string, string>
        {
            ["vnp_RequestId"] = requestId,
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "querydr",
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_TxnRef"] = merchantReference,
            ["vnp_OrderInfo"] = orderInfo,
            ["vnp_TransactionDate"] = transactionDate,
            ["vnp_CreateDate"] = createDate,
            ["vnp_IpAddr"] = DefaultIp,
            ["vnp_SecureHash"] = Sign(string.Join("|", requestId, "2.1.0", "querydr", _options.TmnCode,
                merchantReference, transactionDate, createDate, DefaultIp, orderInfo))
        };

        var response = await PostAsync(body, cancellationToken);
        if (!HasValidSignature(response, QueryResponseFields))
            return new GatewayTransactionResult(merchantReference, null, 0, "UNKNOWN", null, false);

        var code = response.GetValueOrDefault("vnp_ResponseCode");
        // 91 = transaction not found at the provider.
        if (code == "91")
            return new GatewayTransactionResult(merchantReference, null, 0, "NOT_FOUND", null, true);
        if (code != "00")
            throw new BusinessException("GATEWAY_UNAVAILABLE", 503);

        // The transaction status, not the response code, carries the payment outcome.
        var status = response.GetValueOrDefault("vnp_TransactionStatus") switch
        {
            "00" => "SUCCESS",
            "02" => "FAILED",
            _ => "UNKNOWN"
        };

        long.TryParse(response.GetValueOrDefault("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var rawAmount);
        return new GatewayTransactionResult(
            merchantReference, response.GetValueOrDefault("vnp_TransactionNo"),
            rawAmount / 100, status, ParsePayDate(response.GetValueOrDefault("vnp_PayDate")), true);
    }

    public async Task<GatewayRefundResult> RequestRefundAsync(
        GatewayRefundRequest request, CancellationToken cancellationToken)
    {
        EnsureConfigured();

        var requestId = Guid.NewGuid().ToString("N");
        var createDate = Format(DateTimeOffset.UtcNow);
        var transactionDate = Format(request.SessionCreatedAt);
        var transactionType = request.Amount == request.OriginalAmount ? "02" : "03";
        var amount = checked(request.Amount * 100).ToString(CultureInfo.InvariantCulture);
        var orderInfo = "Refund " + request.MerchantReference;
        const string createBy = "system";

        var body = new Dictionary<string, string>
        {
            ["vnp_RequestId"] = requestId,
            ["vnp_Version"] = "2.1.0",
            ["vnp_Command"] = "refund",
            ["vnp_TmnCode"] = _options.TmnCode,
            ["vnp_TransactionType"] = transactionType,
            ["vnp_TxnRef"] = request.MerchantReference,
            ["vnp_Amount"] = amount,
            ["vnp_OrderInfo"] = orderInfo,
            ["vnp_TransactionNo"] = request.GatewayReference,
            ["vnp_TransactionDate"] = transactionDate,
            ["vnp_CreateBy"] = createBy,
            ["vnp_CreateDate"] = createDate,
            ["vnp_IpAddr"] = DefaultIp,
            ["vnp_SecureHash"] = Sign(string.Join("|", requestId, "2.1.0", "refund", _options.TmnCode,
                transactionType, request.MerchantReference, amount, request.GatewayReference,
                transactionDate, createBy, createDate, DefaultIp, orderInfo))
        };

        var response = await PostAsync(body, cancellationToken);
        if (!HasValidSignature(response, RefundResponseFields))
            return new GatewayRefundResult(request.RefundReference, "UNKNOWN", request.Amount, null, false);

        var code = response.GetValueOrDefault("vnp_ResponseCode");
        var transactionStatus = response.GetValueOrDefault("vnp_TransactionStatus");
        var status = code switch
        {
            // 00: accepted. Status 00 completed; 05/06 still being processed; 09 rejected.
            "00" => transactionStatus switch { "00" => "SUCCESS", "09" => "FAILED", _ => "PENDING" },
            // 94: a refund was already requested earlier and is being processed. Never resend.
            "94" => "PENDING",
            // 95: the original payment was not successful at the provider.
            "95" => "FAILED",
            _ => "UNKNOWN"
        };

        var refundedAt = status == "SUCCESS" ? ParsePayDate(response.GetValueOrDefault("vnp_PayDate")) : null;
        return new GatewayRefundResult(request.RefundReference, status, request.Amount, refundedAt, true);
    }

    // The provider documentation defines no standalone refund query. Reconcile through the
    // original transaction query instead, so this stays unavailable rather than guessing.
    public Task<GatewayRefundResult> QueryRefundAsync(string refundReference, CancellationToken cancellationToken)
        => throw new BusinessException("GATEWAY_UNAVAILABLE", 503);

    private async Task<Dictionary<string, string>> PostAsync(
        Dictionary<string, string> body, CancellationToken cancellationToken)
    {
        try
        {
            using var response = await http.PostAsJsonAsync(_options.ApiUrl, body, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new BusinessException("GATEWAY_UNAVAILABLE", 503);

            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var result = new Dictionary<string, string>();
            foreach (var property in document.RootElement.EnumerateObject())
            {
                result[property.Name] = property.Value.ValueKind == JsonValueKind.String
                    ? property.Value.GetString() ?? string.Empty
                    : property.Value.ToString();
            }

            return result;
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException
            || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested))
        {
            throw new BusinessException("GATEWAY_UNAVAILABLE", 503, ex);
        }
    }

    private bool HasValidSignature(Dictionary<string, string> response, string[] fields)
    {
        var received = response.GetValueOrDefault("vnp_SecureHash");
        if (string.IsNullOrEmpty(received)) return false;

        // Missing fields are signed as empty strings.
        var data = string.Join("|", fields.Select(f => response.GetValueOrDefault(f) ?? string.Empty));
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(Sign(data)), Encoding.UTF8.GetBytes(received.ToLowerInvariant()));
    }

    private static string Format(DateTimeOffset value)
        => value.ToOffset(VietnamOffset).ToString(DateFormat, CultureInfo.InvariantCulture);

    private static DateTimeOffset? ParsePayDate(string? value)
        => DateTime.TryParseExact(value, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? new DateTimeOffset(parsed, VietnamOffset)
            : null;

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