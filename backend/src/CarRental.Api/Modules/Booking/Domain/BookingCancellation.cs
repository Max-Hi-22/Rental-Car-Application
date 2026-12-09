using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Booking.Domain;
public sealed class BookingCancellation
{
    public Guid Id { get; init; }
    public Guid BookingId { get; init; }
    public Guid? ActorId { get; init; }
    public CancellationReasonCode CancellationReasonCode { get; init; }
    public string Reason { get; init; } = "";
    public BookingStatus PreviousStatus { get; init; }
    public DateTimeOffset CancelledAt { get; init; }
    public string PolicyVersion { get; init; } = string.Empty;
    public int FeeRateBps { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
