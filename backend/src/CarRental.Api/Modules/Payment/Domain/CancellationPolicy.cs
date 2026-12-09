using CarRental.Api.Shared.Contracts.Enums;

namespace CarRental.Api.Modules.Payment.Domain;

public static class CancellationPolicy
{
    public const string PolicyVersion = "CANCEL_V1";
    public const int NoFeeBps = 0;
    public const int HalfFeeBps = 5_000;
    public const int FullFeeBps = 10_000;

    public static readonly TimeSpan FreeCancellationWindow = TimeSpan.FromHours(24);

    // Fee rate in basis points applied to the eligible advance amount
    public static int GetFeeRateBps(
        CancellationReasonCode reasonCode,
        DateTimeOffset scheduledStartAt,
        DateTimeOffset cancelledAt)
    {
        return reasonCode switch
        {
            CancellationReasonCode.RenterRequest =>
                scheduledStartAt - cancelledAt >= FreeCancellationWindow ? NoFeeBps : HalfFeeBps,
            CancellationReasonCode.RenterNoShow => FullFeeBps,
            _ => NoFeeBps
        };
    }
}