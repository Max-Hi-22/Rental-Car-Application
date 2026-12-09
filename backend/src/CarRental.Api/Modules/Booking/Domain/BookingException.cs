using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Booking.Domain;
// Lifecycle can open a blocking case; participant reports and admin resolution are added in Batch 4/5.
public sealed class BookingException
{
    public Guid Id { get; init; }
    public Guid BookingId { get; init; }
    public ExceptionType ExceptionType { get; init; }
    public BookingExceptionStatus ExceptionStatus { get; set; }
    public bool IsBlocking { get; set; }
    public DateTimeOffset OpenedAt { get; init; }
    public DateTimeOffset? ResolvedAt { get; set; }
    public Guid? ResolvedById { get; set; }
    public ExceptionResolution? Resolution { get; set; }
    public string? ResolutionReason { get; set; }
    public byte[] Version { get; set; } = [];
}
public sealed class BookingExceptionReport
{
    public Guid Id { get; init; }
    public Guid ExceptionId { get; init; }
    public Guid? ReporterId { get; init; }
    public ExceptionType ExceptionType { get; init; }
    public string Reason { get; init; } = "";
    public DateTimeOffset CreatedAt { get; init; }
}
