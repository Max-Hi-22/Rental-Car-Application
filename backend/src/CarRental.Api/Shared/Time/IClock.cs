namespace CarRental.Api.Shared.Time;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
