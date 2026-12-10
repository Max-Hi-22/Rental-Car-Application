namespace CarRental.Api.Shared.Contracts;

// Read-only proof used exclusively by the development trip simulator.
public interface IDevelopmentPaymentProof
{
    Task<bool> HasAppliedSimulatedAdvanceAsync(Guid bookingId, long amount, CancellationToken ct);
}
