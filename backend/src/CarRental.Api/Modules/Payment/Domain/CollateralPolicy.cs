namespace CarRental.Api.Modules.Payment.Domain;

public static class CollateralPolicy
{
    public const string PolicyVersion = "COLLATERAL_V1";

    // Shown to the renter only. It is handled offline and never added to payment amounts.
    public const long RequiredAmount = 15_000_000;
}