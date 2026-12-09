using CarRental.Api.Shared.Errors;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace CarRental.Api.Modules.Account.Application;

public interface IAccountEmailSender
{
    void RequireEnabled();
    Task DeliverAsync(string email, string purpose, string token, CancellationToken ct);
}

// Explicit delivery mode. Never silently fall back from real SMTP to a local file.
public sealed class AccountEmailSender(IConfiguration config, AccountMailSink sink, ILogger<AccountEmailSender> logger) : IAccountEmailSender
{
    private string Mode => config["Account:EmailMode"] ?? (config.GetValue<bool>("Account:EnableDevMailSink") ? "DevSink" : "Disabled");
    private string Username => config["Account:Smtp:Username"]?.Trim() ?? "";
    private string Password => (config["Account:Smtp:AppPassword"] ?? "").Replace(" ", "", StringComparison.Ordinal);

    public void RequireEnabled()
    {
        if (Mode == "DevSink") { sink.RequireEnabled(); return; }
        if (Mode != "Smtp" || !Username.EndsWith("@gmail.com", StringComparison.OrdinalIgnoreCase) || Password.Length == 0)
            throw new BusinessException("EMAIL_DELIVERY_UNAVAILABLE", 503);
    }

    public async Task DeliverAsync(string email, string purpose, string token, CancellationToken ct)
    {
        RequireEnabled();
        try
        {
            if (Mode == "DevSink") { await sink.DeliverAsync(email, purpose, token, ct); return; }
            var (subject, body) = AccountEmailContent.Build(purpose, token);
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Car Rental", Username));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body };
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(20));
            using var client = new SmtpClient { Timeout = 20_000 };
            await client.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls, timeout.Token);
            await client.AuthenticateAsync(Username, Password, timeout.Token);
            await client.SendAsync(message, timeout.Token);
            // Message accepted by SMTP; a failed QUIT must not report the send as failed.
            try { await client.DisconnectAsync(true, timeout.Token); }
            catch (Exception) { logger.LogWarning("SMTP disconnect failed after message acceptance."); }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            // Do not log provider messages, recipient addresses, credentials or verification codes.
            logger.LogWarning("Account email delivery failed for {Purpose}: {FailureType}", purpose, ex.GetType().Name);
            throw new BusinessException("EMAIL_DELIVERY_UNAVAILABLE", 503);
        }
    }
}

public static class AccountEmailContent
{
    public static (string Subject, string Body) Build(string purpose, string token)
    {
        var (title, minutes) = purpose switch
        {
            "EMAIL_VERIFY" => ("Xác minh email", 5),
            "PASSWORD_RESET" => ("Khôi phục mật khẩu", 30),
            "EMAIL_CHANGE" => ("Xác nhận địa chỉ email mới", 30),
            _ => throw new ArgumentException("Unsupported email purpose.", nameof(purpose))
        };
        return ($"[Car Rental] {title}", $"{title}\n\nMã của bạn:\n{token}\n\nMã chỉ dùng một lần, có hiệu lực trong {minutes} phút. Không chia sẻ mã này. Nếu bạn không yêu cầu, hãy bỏ qua email.\n\nCar Rental");
    }
}
