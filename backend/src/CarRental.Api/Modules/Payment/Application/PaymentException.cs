namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentException(string code, int status) : Exception(code)
{
    public string Code { get; } = code;
    public int Status { get; } = status;
}