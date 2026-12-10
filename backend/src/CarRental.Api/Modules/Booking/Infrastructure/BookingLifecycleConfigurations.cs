using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Booking.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
namespace CarRental.Api.Modules.Booking.Infrastructure;
public sealed class BookingCancellationConfiguration : IEntityTypeConfiguration<BookingCancellation>
{
    public void Configure(EntityTypeBuilder<BookingCancellation> e)
    {
        e.ToTable("booking_cancellations", t => t.HasCheckConstraint("CK_booking_cancellation_rate", "[fee_rate_bps] BETWEEN 0 AND 10000"));
        e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.ActorId).HasColumnName("actor_id");
        e.Property(x => x.CancellationReasonCode).HasColumnName("cancellation_reason_code").HasConversion(new WireEnumValueConverter<CancellationReasonCode>()).HasColumnType("varchar(48)");
        e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(1000);
        e.Property(x => x.PreviousStatus).HasColumnName("previous_status").HasConversion(new WireEnumValueConverter<BookingStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.CancelledAt).HasColumnName("cancelled_at");
        e.Property(x => x.PolicyVersion).HasColumnName("policy_version").HasColumnType("varchar(32)").HasMaxLength(32).IsRequired();
        e.Property(x => x.FeeRateBps).HasColumnName("fee_rate_bps");
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.HasIndex(x => x.BookingId).IsUnique();
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorId);
    }
}
public sealed class BookingExceptionConfiguration : IEntityTypeConfiguration<BookingException>
{
    public void Configure(EntityTypeBuilder<BookingException> e)
    {
        e.ToTable("booking_exceptions", t =>
        {
            t.HasCheckConstraint("CK_booking_exception_status", "[exception_status] IN ('OPEN','RESOLVED','DISMISSED')");
            t.HasCheckConstraint("CK_booking_exception_type", "[exception_type] IN ('RENTER_NO_SHOW','OWNER_NO_SHOW','VEHICLE_MISMATCH','COLLATERAL_UNAVAILABLE','VEHICLE_UNAVAILABLE','ELIGIBILITY_FAILED','TRIP_OVERDUE','TRIP_EARLY_END','FALSE_TRIP_STATUS','OTHER','VEHICLE_DAMAGE','COLLATERAL_NOT_RETURNED')");
        }); e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.BookingId).HasColumnName("booking_id");
        e.Property(x => x.ExceptionType).HasColumnName("exception_type").HasConversion(new WireEnumValueConverter<ExceptionType>()).HasColumnType("varchar(48)");
        e.Property(x => x.ExceptionStatus).HasColumnName("exception_status").HasConversion(new WireEnumValueConverter<BookingExceptionStatus>()).HasColumnType("varchar(48)");
        e.Property(x => x.IsBlocking).HasColumnName("is_blocking");
        e.Property(x => x.OpenedAt).HasColumnName("opened_at");
        e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
        e.Property(x => x.ResolvedById).HasColumnName("resolved_by_id");
        e.Property(x => x.Resolution).HasColumnName("resolution").HasConversion(new WireEnumValueConverter<ExceptionResolution>()).HasColumnType("varchar(48)");
        e.Property(x => x.ResolutionReason).HasColumnName("resolution_reason").HasMaxLength(1000);
        e.Property(x => x.Version).HasColumnName("version").IsRowVersion();
        e.HasIndex(x => x.BookingId).IsUnique().HasFilter("[exception_status] = 'OPEN'");
        e.HasOne<RentalBooking>().WithMany().HasForeignKey(x => x.BookingId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ResolvedById);
    }
}
public sealed class BookingExceptionReportConfiguration : IEntityTypeConfiguration<BookingExceptionReport>
{
    public void Configure(EntityTypeBuilder<BookingExceptionReport> e)
    {
        e.ToTable("exception_reports"); e.HasKey(x => x.Id);
        e.Property(x => x.Id).HasColumnName("id");
        e.Property(x => x.ExceptionId).HasColumnName("exception_id");
        e.Property(x => x.ReporterId).HasColumnName("reporter_id");
        e.Property(x => x.ExceptionType).HasColumnName("exception_type").HasConversion(new WireEnumValueConverter<ExceptionType>()).HasColumnType("varchar(48)");
        e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(1000);
        e.Property(x => x.CreatedAt).HasColumnName("created_at");
        e.HasOne<BookingException>().WithMany().HasForeignKey(x => x.ExceptionId);
        e.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReporterId);
    }
}
