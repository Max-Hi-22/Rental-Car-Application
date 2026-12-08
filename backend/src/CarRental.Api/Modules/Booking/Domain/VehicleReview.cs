using CarRental.Api.Shared.Contracts.Enums;
namespace CarRental.Api.Modules.Booking.Domain;
public sealed class VehicleReview
{
 public Guid Id {get;init;}=Guid.NewGuid(); public Guid BookingId {get;init;} public Guid VehicleIdentityId {get;init;} public Guid VehicleId {get;init;} public Guid RenterId {get;init;} public Guid OwnerId {get;init;}
 public int Rating {get;set;} public string? Comment {get;set;} public ReviewModerationStatus ModerationStatus {get;set;}
 public string? HiddenReason {get;set;} public DateTimeOffset? DeletedAt {get;set;} public DateTimeOffset CreatedAt {get;init;} public DateTimeOffset UpdatedAt {get;set;} public byte[] Version {get;set;}=[];
}
public sealed class VehicleReviewReply
{
 public Guid Id {get;init;}=Guid.NewGuid(); public Guid ReviewId {get;init;} public Guid OwnerId {get;init;} public string Comment {get;set;}="";
 public ReviewModerationStatus ModerationStatus {get;set;} public string? HiddenReason {get;set;} public DateTimeOffset? DeletedAt {get;set;} public DateTimeOffset CreatedAt {get;init;} public DateTimeOffset UpdatedAt {get;set;} public byte[] Version {get;set;}=[];
}
public sealed class ReviewHistory
{
 public Guid Id {get;init;}=Guid.NewGuid(); public Guid ReviewId {get;init;} public Guid? ReplyId {get;init;} public Guid? ActorId {get;init;} public string Action {get;init;}=""; public string? BeforeJson {get;init;} public string? AfterJson {get;init;} public string? Reason {get;init;} public DateTimeOffset RecordedAt {get;init;}
}
