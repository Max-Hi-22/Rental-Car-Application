using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public sealed class PaymentApplication
{
    public Guid Id { get; set; }
    public Guid TransactionId { get; set; }
    public Guid BookingId { get; set; }
    public Guid PaymentId { get; set; }
    public PaymentApplicationDecision Decision { get; set; }
    public string ReasonCode { get; set; } = string.Empty;
    public DateTimeOffset DecidedAt { get; set; }
}