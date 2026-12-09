using CarRental.Api.Modules.Payment.Domain;
using CarRental.Api.Shared.Contracts;
using CarRental.Api.Shared.Contracts.Enums;
using Xunit;

namespace CarRental.UnitTests;

public sealed class FinancialObligationPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 8, 0, 0, TimeSpan.Zero);

    private sealed class Scenario
    {
        public BookingFinancialSnapshotDto Snapshot { get; set; }
        public PaymentSummaryDto Summary { get; set; }
        public List<PaymentRecord> Records { get; } = [];
        public List<PaymentSession> Sessions { get; } = [];
        public List<PaymentTransaction> Transactions { get; } = [];
        public List<Refund> Refunds { get; } = [];
        public CancellationSettlement? Cancellation { get; set; }
        public OwnerSettlement? Owner { get; set; }
        public List<OwnerSettlementEntry> Entries { get; } = [];

        public Scenario(BookingStatus status)
        {
            var id = Guid.NewGuid();
            Snapshot = new BookingFinancialSnapshotDto(
                BookingId: id, RenterId: Guid.NewGuid(), OwnerId: Guid.NewGuid(), VehicleId: Guid.NewGuid(),
                VehicleIdentityId: Guid.NewGuid(), BookingStatus: status, ScheduledStartAt: Now.AddDays(-2),
                ScheduledEndAt: Now.AddDays(-1), ConfirmedAt: null, CompletedAt: null, CancelledAt: null,
                BaseRentalFee: 1100, DiscountAmount: 100, TotalRentalFee: 1000, AdvancePaymentAmount: 400,
                RemainingRentalFee: 600, AdminSubsidyAmount: 100, OwnerDiscountAmount: 0, OwnerRentalEntitlement: 1100,
                FundingSource: FundingSource.Admin, PromotionId: null, PromotionVersion: null, Currency: "VND",
                BillingPolicyVersion: "BILLING_V1", CancellationPolicyVersion: "CANCEL_V1", CancellationReasonCode: null, StateVersion: 3);
            Summary = new PaymentSummaryDto(
                BookingId: id, TotalRentalFee: 1000, AdvancePaymentAmount: 400, RemainingRentalFee: 600,
                AppliedAdvanceAmount: 0, AppliedRemainingAmount: 0, CancellationEligibleAdvanceAmount: 0,
                PaymentStatus: OverallPaymentStatus.Unpaid, OutstandingAmount: 0, PayableAmount: 0,
                PaymentEligible: false, EligiblePaymentKinds: [], CancellationFeeAmount: 0, RefundAmount: 0,
                RefundPendingAmount: 0, HasUnresolvedTransactions: false, CancellationReconciliationPending: false,
                RemainingDueAt: null, RemainingOverdue: false, Currency: "VND", IsSimulated: true);
            Assert.True(PaymentObligationFactory.TryCreate(id, 1000, 400, 600, out var records));
            Records.AddRange(records);
        }

        public PaymentSession Session(PaymentKind kind, PaymentSessionStatus status, PaymentMethod method = PaymentMethod.Vnpay)
        {
            var record = Records.Single(r => r.PaymentKind == kind);
            var session = new PaymentSession { Id = Guid.NewGuid(), BookingId = Snapshot.BookingId,
                PaymentId = record.Id, ExpectedAmount = record.ExpectedAmount, PaymentMethod = method,
                SessionStatus = status, CreatedAt = Now.AddDays(-1), ExpiresAt = Now.AddDays(-1).AddMinutes(15) };
            Sessions.Add(session);
            return session;
        }

        public PaymentTransaction Charge(PaymentKind kind, PaymentApplicationStatus application)
        {
            var session = Session(kind, PaymentSessionStatus.Succeeded);
            var record = Records.Single(r => r.Id == session.PaymentId);
            var transaction = new PaymentTransaction { Id = Guid.NewGuid(), BookingId = Snapshot.BookingId,
                PaymentId = record.Id, SessionId = session.Id, Amount = record.ExpectedAmount,
                TransactionStatus = PaymentTransactionStatus.VerifiedSuccess, ApplicationStatus = application };
            Transactions.Add(transaction);
            if (application == PaymentApplicationStatus.Applied)
            {
                record.AppliedAmount = transaction.Amount;
                record.PaymentRecordStatus = PaymentRecordStatus.Paid;
                record.PaidAt = Now;
                Summary = kind == PaymentKind.Advance ? Summary with { AppliedAdvanceAmount = transaction.Amount }
                    : Summary with { AppliedRemainingAmount = transaction.Amount };
            }
            return transaction;
        }

        public Refund RefundCharge(PaymentTransaction transaction, long amount, RefundPurpose purpose)
        {
            var refund = new Refund { Id = Guid.NewGuid(), BookingId = Snapshot.BookingId,
                TransactionId = transaction.Id, Amount = amount, RefundPurpose = purpose,
                CancellationId = purpose is RefundPurpose.Cancellation or RefundPurpose.NoTripCorrection ? Cancellation?.CancellationId : null,
                RefundStatus = RefundStatus.Succeeded, RefundedAt = Now };
            Refunds.Add(refund);
            return refund;
        }

        public void SettleOwner(string kind, long amount)
        {
            Owner ??= new OwnerSettlement { Id = Guid.NewGuid(), BookingId = Snapshot.BookingId, OwnerId = Snapshot.OwnerId,
                SettlementStatus = SettlementStatus.SettledSimulated, RecognizedAt = Now };
            Entries.Add(new OwnerSettlementEntry { Id = Guid.NewGuid(), BookingId = Snapshot.BookingId, OwnerId = Snapshot.OwnerId,
                SettlementId = Owner.Id, EntryKind = kind, Amount = amount, RecordedAt = Now });
        }

        public void SettleCancellation(long advance, long fee)
        {
            Cancellation = new CancellationSettlement { Id = Guid.NewGuid(), BookingId = Snapshot.BookingId,
                CancellationId = Guid.NewGuid(), EligibleAdvanceAmount = advance, CancellationFeeAmount = fee,
                OrdinaryRefundAmount = advance - fee, SettledAt = Now };
            Summary = Summary with { CancellationEligibleAdvanceAmount = advance, CancellationFeeAmount = fee,
                PaymentStatus = advance == 0 ? OverallPaymentStatus.Unpaid : fee == advance ? OverallPaymentStatus.CancellationSettled
                    : fee == 0 ? OverallPaymentStatus.Refunded : OverallPaymentStatus.PartiallyRefunded };
        }

        public bool HasOpen() => FinancialObligationPolicy.HasOpen(Snapshot, Summary, Records, Sessions, Transactions, Refunds,
            Cancellation, Owner, Entries);
    }

    private static Scenario Completed()
    {
        var s = new Scenario(BookingStatus.Completed);
        s.Charge(PaymentKind.Advance, PaymentApplicationStatus.Applied);
        s.Charge(PaymentKind.Remaining, PaymentApplicationStatus.Applied);
        s.Summary = s.Summary with { PaymentStatus = OverallPaymentStatus.FullyPaid };
        s.SettleOwner(OwnerSettlementEntryKinds.CustomerRental, 1000);
        s.SettleOwner(OwnerSettlementEntryKinds.AdminSubsidy, 100);
        return s;
    }

    private static Scenario Cancelled(long fee = 200)
    {
        var s = new Scenario(BookingStatus.Cancelled);
        var advance = s.Charge(PaymentKind.Advance, PaymentApplicationStatus.Applied);
        s.SettleCancellation(400, fee);
        if (fee < 400) s.RefundCharge(advance, 400 - fee, RefundPurpose.Cancellation);
        if (fee > 0) s.SettleOwner(OwnerSettlementEntryKinds.CancellationFee, fee);
        return s;
    }

    [Fact] public void CompletedPaidAndSettledIsNotAnObligation() => Assert.False(Completed().HasOpen());

    [Theory]
    [InlineData(BookingStatus.Pending)]
    [InlineData(BookingStatus.Accepted)]
    [InlineData(BookingStatus.Confirmed)]
    [InlineData(BookingStatus.InProgress)]
    public void NonTerminalAlwaysBlocks(BookingStatus status)
    {
        var s = Completed(); s.Snapshot = s.Snapshot with { BookingStatus = status };
        Assert.True(s.HasOpen());
    }

    [Fact] public void MissingOwnerSettlementBlocks() { var s = Completed(); s.Owner = null; s.Entries.Clear(); Assert.True(s.HasOpen()); }
    [Fact] public void PendingOwnerSettlementBlocks() { var s = Completed(); s.Owner!.SettlementStatus = SettlementStatus.Pending; Assert.True(s.HasOpen()); }
    [Fact] public void WrongOwnerEntitlementBlocks() { var s = Completed(); s.Entries.RemoveAt(1); Assert.True(s.HasOpen()); }
    [Fact] public void OutstandingBlocks() { var s = Completed(); s.Summary = s.Summary with { OutstandingAmount = 600 }; Assert.True(s.HasOpen()); }
    [Fact] public void RefundPendingAmountBlocks() { var s = Completed(); s.Summary = s.Summary with { RefundPendingAmount = 10 }; Assert.True(s.HasOpen()); }
    [Fact] public void UnresolvedTransactionsFlagBlocks() { var s = Completed(); s.Summary = s.Summary with { HasUnresolvedTransactions = true }; Assert.True(s.HasOpen()); }
    [Fact] public void CancellationReconciliationFlagBlocks() { var s = Cancelled(); s.Summary = s.Summary with { CancellationReconciliationPending = true }; Assert.True(s.HasOpen()); }
    [Fact] public void MissingPaymentRecordBlocks() { var s = Completed(); s.Records.RemoveAt(0); Assert.True(s.HasOpen()); }
    [Fact] public void MissingChargeEvidenceBlocks() { var s = Completed(); s.Transactions.Clear(); Assert.True(s.HasOpen()); }

    [Theory]
    [InlineData(PaymentSessionStatus.Pending)]
    [InlineData(PaymentSessionStatus.Unknown)]
    [InlineData(PaymentSessionStatus.Closed)]
    [InlineData(PaymentSessionStatus.Succeeded)]
    public void UnconfirmedSessionBlocks(PaymentSessionStatus status)
    {
        var s = Completed(); s.Session(PaymentKind.Remaining, status); Assert.True(s.HasOpen());
    }

    [Theory]
    [InlineData(PaymentSessionStatus.Failed)]
    [InlineData(PaymentSessionStatus.Expired)]
    public void DefinitivelyUnpaidSessionDoesNotBlock(PaymentSessionStatus status)
    {
        var s = Completed(); s.Session(PaymentKind.Advance, status); Assert.False(s.HasOpen());
    }

    [Fact] public void ClosedCashWithoutChargeDoesNotBlock() { var s = Completed(); s.Session(PaymentKind.Remaining, PaymentSessionStatus.Closed, PaymentMethod.CashSimulated); Assert.False(s.HasOpen()); }
    [Fact] public void UnknownChargeBlocks() { var s = Completed(); s.Charge(PaymentKind.Advance, PaymentApplicationStatus.Unapplied).TransactionStatus = PaymentTransactionStatus.Unknown; Assert.True(s.HasOpen()); }
    [Fact] public void PendingApplicationBlocks() { var s = Completed(); s.Charge(PaymentKind.Advance, PaymentApplicationStatus.PendingApplication); Assert.True(s.HasOpen()); }
    [Fact] public void UnappliedChargeWithoutRefundBlocks() { var s = Completed(); s.Charge(PaymentKind.Advance, PaymentApplicationStatus.Unapplied); Assert.True(s.HasOpen()); }
    [Fact] public void FullyRefundedDuplicateDoesNotBlock() { var s = Completed(); var t = s.Charge(PaymentKind.Advance, PaymentApplicationStatus.Unapplied); s.RefundCharge(t, 400, RefundPurpose.Duplicate); Assert.False(s.HasOpen()); }

    [Theory]
    [InlineData(RefundStatus.Pending)]
    [InlineData(RefundStatus.Failed)]
    [InlineData(RefundStatus.Unknown)]
    public void UnresolvedRefundBlocksEvenIfSummaryIsStale(RefundStatus status)
    {
        var s = Cancelled(); s.Refunds[0].RefundStatus = status; Assert.True(s.HasOpen());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(200)]
    [InlineData(400)]
    public void CancelledAndSettledDoesNotBlock(long fee) => Assert.False(Cancelled(fee).HasOpen());

    [Fact] public void MissingCancellationSettlementBlocks() { var s = Cancelled(); s.Cancellation = null; Assert.True(s.HasOpen()); }
    [Fact] public void MissingOrdinaryRefundBlocks() { var s = Cancelled(); s.Refunds.Clear(); Assert.True(s.HasOpen()); }
    [Fact] public void PendingCancellationSettlementBlocks() { var s = Cancelled(); s.Cancellation!.ReconciliationPending = true; Assert.True(s.HasOpen()); }
    [Fact] public void MissingCancellationFeeSettlementBlocks() { var s = Cancelled(); s.Owner = null; s.Entries.Clear(); Assert.True(s.HasOpen()); }
    [Fact] public void CancelledBeforePaymentNeedsNoOwnerSettlement() { var s = new Scenario(BookingStatus.Cancelled); s.SettleCancellation(0, 0); Assert.False(s.HasOpen()); }
    [Fact] public void CancelledBeforePaymentStillNeedsCancellationSettlement() => Assert.True(new Scenario(BookingStatus.Cancelled).HasOpen());

    [Theory]
    [InlineData(BookingStatus.Rejected)]
    [InlineData(BookingStatus.Expired)]
    public void TerminalWithoutChargesDoesNotBlock(BookingStatus status) => Assert.False(new Scenario(status).HasOpen());

    [Fact] public void ExpiredWithLateChargeAndRefundDoesNotBlock()
    {
        var s = new Scenario(BookingStatus.Expired);
        var charge = s.Charge(PaymentKind.Advance, PaymentApplicationStatus.Unapplied);
        s.RefundCharge(charge, 400, RefundPurpose.LateSuccess);
        Assert.False(s.HasOpen());
    }
}
