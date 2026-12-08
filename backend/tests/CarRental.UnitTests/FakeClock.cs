using CarRental.Api.Shared.Time;

namespace CarRental.UnitTests;

public sealed class FakeClock(DateTimeOffset initialTime) : IClock
{
    public DateTimeOffset UtcNow { get; private set; } = initialTime.ToUniversalTime();
    public void Advance(TimeSpan duration) => UtcNow = UtcNow.Add(duration);
}
