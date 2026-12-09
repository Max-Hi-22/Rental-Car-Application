using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

public class PaymentObligationFactoryTests
{
    private static readonly Guid BookingId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public void TryCreate_WhenAmountsAreConsistent_CreatesUnpaidAdvanceAndRemaining()
    {
        var ok = PaymentObligationFactory.TryCreate(BookingId, 1_400_001, 560_000, 840_001, out var records);

        Assert.True(ok);
        Assert.Equal(2, records.Count);

        var advance = Assert.Single(records, r => r.PaymentKind == PaymentKind.Advance);
        Assert.Equal(560_000, advance.ExpectedAmount);

        var remaining = Assert.Single(records, r => r.PaymentKind == PaymentKind.Remaining);
        Assert.Equal(840_001, remaining.ExpectedAmount);

        Assert.All(records, r =>
        {
            Assert.Equal(BookingId, r.BookingId);
            Assert.Equal(0, r.AppliedAmount);
            Assert.Equal(PaymentRecordStatus.Unpaid, r.PaymentRecordStatus);
        });
    }

    [Theory]
    [InlineData(1_400_001, 0, 1_400_001)]        // advance must be at least 1
    [InlineData(1_400_001, 1_400_001, 0)]        // remaining must be at least 1
    [InlineData(1_400_001, 560_000, 840_000)]    // parts do not add up to the total
    public void TryCreate_WhenAmountsAreInvalid_ReturnsFalse(long total, long advance, long remaining)
    {
        var ok = PaymentObligationFactory.TryCreate(BookingId, total, advance, remaining, out var records);

        Assert.False(ok);
        Assert.Empty(records);
    }

    [Fact]
    public void TryCreate_WhenBookingIdIsEmpty_ReturnsFalse()
        => Assert.False(PaymentObligationFactory.TryCreate(Guid.Empty, 1_400_001, 560_000, 840_001, out _));
}