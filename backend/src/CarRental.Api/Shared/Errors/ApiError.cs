namespace CarRental.Api.Shared.Errors;

public sealed record ApiError(
    string Code,
    string? Field,
    string Message
);