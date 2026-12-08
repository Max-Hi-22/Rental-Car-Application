using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingRequestPolicyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a b")]
    [InlineData("a\nb")]
    public void RejectsInvalidKey(string? key) => Assert.Throws<BookingRequestException>(() => BookingRequestPolicy.NormalizeKey(key));

    [Fact]
    public void KeyIsNotSilentlyTrimmedOrLowercased() => Assert.Equal("AbC-123", BookingRequestPolicy.NormalizeKey("AbC-123"));

    [Fact]
    public void FingerprintIsStableAndBindsAllInput()
    {
        var input = new CreateBookingRequest(Guid.NewGuid(), CollateralType.Cash15M, true);
        var hash = BookingRequestPolicy.Fingerprint(input);
        Assert.Equal(hash, BookingRequestPolicy.Fingerprint(input with { }));
        Assert.False(hash.SequenceEqual(BookingRequestPolicy.Fingerprint(input with { CollateralAcknowledged = false })));
        Assert.False(hash.SequenceEqual(BookingRequestPolicy.Fingerprint(input with { QuoteId = Guid.NewGuid() })));
    }

    [Fact]
    public void RejectsEmptyVehicleId()
    {
        var now = new DateTimeOffset(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
        Assert.Throws<BookingRequestException>(() => BookingRequestPolicy.ValidatePeriod(Guid.Empty, now.AddDays(1), now.AddDays(1).AddHours(2), now));
    }

    [Fact]
    public void RedactionDoesNotRecalculateMoneyAndChangesAreDetected()
    {
        var now = new DateTimeOffset(2026, 12, 8, 8, 0, 0, TimeSpan.Zero);
        var quote = new RentalQuoteDto(Guid.NewGuid(), Guid.NewGuid(), now.AddDays(1), now.AddDays(1).AddHours(2),
            PricingMode.Hourly, 120, 2, 100000, 200000, 0, 200000, 80000, 120000, 0, 0, 200000,
            "VND", null, null, null, FundingSource.None, now.AddMinutes(10), "BILLING_V1", "CANCEL_V1", "COLLATERAL_V1", 15000000, [CollateralType.Cash15M]);
        var visible = BookingRequestPolicy.CustomerQuote(quote);
        Assert.Equal(quote.TotalRentalFee, visible.TotalRentalFee);
        Assert.Equal(quote.AdvancePaymentAmount, visible.AdvancePaymentAmount);
        Assert.Null(visible.OwnerRentalEntitlement);
        Assert.True(BookingRequestPolicy.SameTerms(quote, quote with { }));
        Assert.False(BookingRequestPolicy.SameTerms(quote, quote with { CancellationPolicyVersion = "CANCEL_V2" }));
        Assert.False(BookingRequestPolicy.SameTerms(quote, quote with { TotalRentalFee = 199000 }));
    }
}
