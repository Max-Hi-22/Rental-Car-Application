namespace CarRental.Api.Shared.Contracts;

public sealed record PagedDto<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalItems,
    int TotalPages
);
