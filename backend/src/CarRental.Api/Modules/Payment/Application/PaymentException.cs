using CarRental.Api.Shared.Errors;

namespace CarRental.Api.Modules.Payment.Application;

public sealed class PaymentException(string code, int status) : BusinessException(code, status);
