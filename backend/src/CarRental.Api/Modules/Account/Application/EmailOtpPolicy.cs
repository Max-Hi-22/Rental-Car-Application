using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CarRental.Api.Modules.Account.Domain;

namespace CarRental.Api.Modules.Account.Application;

public static class EmailOtpPolicy
{
    public const int MaxAttempts = 5;
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(5);
    public static string Generate() => RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture);
    public static bool IsCode(string? code) => code is { Length: 6 } && code.All(c => c is >= '0' and <= '9');

    public static byte[] Hash(byte[] masterKey, Guid tokenId, Guid accountId, string code)
    {
        // Separate the OTP key domain from JWT signatures; bind each code to one issuance/account.
        var key = HMACSHA256.HashData(masterKey, "CarRental/EmailOtp/v1"u8);
        try { return HMACSHA256.HashData(key, Encoding.UTF8.GetBytes($"{tokenId:N}:{accountId:N}:{code}")); }
        finally { CryptographicOperations.ZeroMemory(key); }
    }

    // Caller persists the result under the account lock, even when verification fails.
    public static bool TryConsume(AccountActionToken token, string code, byte[] masterKey, DateTimeOffset now)
    {
        if (token.Purpose is not ("EMAIL_VERIFY" or "EMAIL_CHANGE") || token.UsedAt is not null || token.ExpiresAt <= now || token.FailedAttempts >= MaxAttempts || !IsCode(code)) return false;
        var valid = CryptographicOperations.FixedTimeEquals(token.TokenHash, Hash(masterKey, token.Id, token.AccountId, code));
        if (valid) token.UsedAt = now;
        else if (++token.FailedAttempts >= MaxAttempts) token.UsedAt = now;
        return valid;
    }
}
