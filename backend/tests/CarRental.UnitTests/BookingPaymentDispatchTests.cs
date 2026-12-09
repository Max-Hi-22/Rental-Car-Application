using System.Text.Json;
using CarRental.Api.Modules.Booking.Application;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Persistence;
using Xunit;

namespace CarRental.UnitTests;

public sealed class BookingPaymentDispatchTests
{
    private static readonly Guid BookingId = Guid.NewGuid();
    private static OutboxMessage Event(string type, object payload) => new()
    {
        AggregateId = BookingId, EventType = type, SchemaVersion = 1,
        PayloadJson = JsonSerializer.Serialize(payload, new JsonSerializerOptions(JsonSerializerDefaults.Web))
    };
    [Theory]
    [InlineData("TRIP_COMPLETED")]
    [InlineData("BOOKING_EXCEPTION_CHANGED")]
    public async Task RoutesKnownEvent(string type)
    {
        var payment = new RecordingPayment();
        Assert.True(await new BookingPaymentEventDispatcher(payment).DispatchAsync(Event(type, new { bookingId = BookingId }), CancellationToken.None));
        Assert.Equal(type, payment.LastEvent);
        Assert.Equal(BookingId, payment.LastBooking);
    }
    [Fact]
    public async Task CancellationForwardsPaymentInstructionWithoutRecalculatingFee()
    {
        var payment = new RecordingPayment();
        var data = new BookingCancellationInstructionDto(BookingId, Guid.NewGuid(), Guid.NewGuid(),
            Enum.GetValues<CancellationReasonCode>()[0], DateTimeOffset.UtcNow, "CANCEL_V7", 1234, BookingStatus.Confirmed, 3);
        Assert.True(await new BookingPaymentEventDispatcher(payment).DispatchAsync(Event("BOOKING_CANCELLED", data), CancellationToken.None));
        Assert.Equal(data, payment.Instruction);
    }
    [Fact]
    public async Task MismatchedAggregateCannotReachPayment()
    {
        var payment = new RecordingPayment();
        await Assert.ThrowsAsync<InvalidOperationException>(() => new BookingPaymentEventDispatcher(payment).DispatchAsync(Event("TRIP_COMPLETED", new { bookingId = Guid.NewGuid() }), CancellationToken.None));
        Assert.Null(payment.LastEvent);
    }
    [Fact]
    public async Task UnrelatedEventIsNotConsumed()
    {
        var payment = new RecordingPayment();
        Assert.False(await new BookingPaymentEventDispatcher(payment).DispatchAsync(Event("BOOKING_STATUS_CHANGED", new { bookingId = BookingId }), CancellationToken.None));
        Assert.Null(payment.LastEvent);
    }
    private sealed class RecordingPayment : IPaymentBookingService
    {
        public string? LastEvent { get; private set; }
        public Guid LastBooking { get; private set; }
        public BookingCancellationInstructionDto? Instruction { get; private set; }
        public Task ProcessCancellationAsync(BookingCancellationInstructionDto instruction, CancellationToken ct) { Instruction = instruction; return Task.CompletedTask; }
        public Task OnTripCompletedAsync(Guid bookingId, CancellationToken ct) { LastEvent = "TRIP_COMPLETED"; LastBooking = bookingId; return Task.CompletedTask; }
        public Task OnExceptionChangedAsync(Guid bookingId, CancellationToken ct) { LastEvent = "BOOKING_EXCEPTION_CHANGED"; LastBooking = bookingId; return Task.CompletedTask; }
        public Task InitializeObligationsAsync(BookingFinancialSnapshotDto snapshot, CancellationToken ct) => throw new NotSupportedException();
        public Task<PaymentSummaryDto> GetPaymentSummaryAsync(Guid bookingId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> HasOpenFinancialObligationsAsync(Guid bookingId, CancellationToken ct) => throw new NotSupportedException();
        public Task<ReconciliationResultDto> ReconcileAdvanceAsync(Guid bookingId, CancellationToken ct) => throw new NotSupportedException();
        public Task ApplyBookingPaymentDecisionAsync(PaymentApplicationDecisionDto decision, CancellationToken ct) => throw new NotSupportedException();
    }
}
