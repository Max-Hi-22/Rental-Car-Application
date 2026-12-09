using System.Collections.Concurrent;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CarRental.Api.Shared.Contracts;

namespace CarRental.Api.Modules.Payment.Infrastructure;

// Deterministic in-memory gateway used for automated tests and local fake mode only.
public sealed class FakePaymentGateway(string signingKey) : IPaymentGateway
{
    private readonly byte[] _key = Encoding.UTF8.GetBytes(signingKey);
    private readonly ConcurrentDictionary<string, GatewayTransactionResult> _transactions = new();
    private readonly ConcurrentDictionary<string, GatewayRefundResult> _refunds = new();

    public Task<GatewaySessionResult> CreateSessionAsync(GatewaySessionRequest request, CancellationToken cancellationToken)
    {
        var url = $"https://fake-gateway.local/pay?ref={Uri.EscapeDataString(request.MerchantReference)}";
        return Task.FromResult(new GatewaySessionResult(request.MerchantReference, url));
    }

    public Task<GatewayTransactionResult> VerifyCallbackAsync(IReadOnlyDictionary<string, string> parameters, CancellationToken cancellationToken)
    {
        if (!parameters.TryGetValue("ref", out var reference)
            || !parameters.TryGetValue("amount", out var amountText)
            || !parameters.TryGetValue("status", out var status)
            || !parameters.TryGetValue("signature", out var signature)
            || !long.TryParse(amountText, NumberStyles.None, CultureInfo.InvariantCulture, out var amount))
        {
            return Task.FromResult(new GatewayTransactionResult(
                parameters.GetValueOrDefault("ref") ?? string.Empty, null, 0, "FAILED", null, false));
        }

        parameters.TryGetValue("paidAt", out var paidAtText);
        var expected = Sign(reference, amount, status, paidAtText ?? string.Empty);
        var valid = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(signature));

        DateTimeOffset? paidAt = DateTimeOffset.TryParse(paidAtText, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal, out var parsed) ? parsed : null;

        var result = new GatewayTransactionResult(
            reference, valid ? $"FAKE-{reference}" : null, amount, status, paidAt, valid);

        if (valid)
        {
            _transactions[reference] = result;
        }

        return Task.FromResult(result);
    }

    public Task<GatewayTransactionResult> QueryTransactionAsync(string merchantReference, DateTimeOffset sessionCreatedAt, CancellationToken cancellationToken)
    {
        var result = _transactions.TryGetValue(merchantReference, out var found)
            ? found
            : new GatewayTransactionResult(merchantReference, null, 0, "UNKNOWN", null, true);
        return Task.FromResult(result);
    }

    public Task<GatewayRefundResult> RequestRefundAsync(GatewayRefundRequest request, CancellationToken cancellationToken)
    {
        // Idempotent per refund reference.
        var result = _refunds.GetOrAdd(request.RefundReference, _ =>
            new GatewayRefundResult(request.RefundReference, "SUCCESS", request.Amount, DateTimeOffset.UtcNow, true));
        return Task.FromResult(result);
    }

    public Task<GatewayRefundResult> QueryRefundAsync(string refundReference, CancellationToken cancellationToken)
    {
        var result = _refunds.TryGetValue(refundReference, out var found)
            ? found
            : new GatewayRefundResult(refundReference, "UNKNOWN", 0, null, true);
        return Task.FromResult(result);
    }

    // Test helper: builds a correctly signed callback parameter set.
    public IReadOnlyDictionary<string, string> BuildSignedCallback(string reference, long amount, string status, DateTimeOffset? paidAt)
    {
        var paid = paidAt?.UtcDateTime.ToString("O", CultureInfo.InvariantCulture) ?? string.Empty;
        return new Dictionary<string, string>
        {
            ["ref"] = reference,
            ["amount"] = amount.ToString(CultureInfo.InvariantCulture),
            ["status"] = status,
            ["paidAt"] = paid,
            ["signature"] = Sign(reference, amount, status, paid)
        };
    }

    private string Sign(string reference, long amount, string status, string paidAt)
    {
        var payload = $"{reference}|{amount.ToString(CultureInfo.InvariantCulture)}|{status}|{paidAt}";
        return Convert.ToHexString(HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(payload)));
    }
}