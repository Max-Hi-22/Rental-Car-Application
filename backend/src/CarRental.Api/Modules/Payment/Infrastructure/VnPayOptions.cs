namespace CarRental.Api.Modules.Payment.Infrastructure;

public sealed class VnPayOptions
{
    public const string SectionName = "VnPay";

    public bool EnableLocalSimulation { get; set; }

    public string TmnCode { get; set; } = string.Empty;
    public string HashSecret { get; set; } = string.Empty;
    public string PaymentUrl { get; set; } = string.Empty;
    public string ApiUrl { get; set; } = "https://sandbox.vnpayment.vn/merchant_webapi/api/transaction";
    public string ReturnUrl { get; set; } = string.Empty;
}