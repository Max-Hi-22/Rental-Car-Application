namespace CarRental.Api.Shared.Contracts;
public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<CancellationToken, Task<T>> action, CancellationToken cancellationToken);
}
public interface IVehicleScheduleLock
{
    Task AcquireAsync(Guid vehicleIdentityId, CancellationToken cancellationToken);
}
public interface ISharedLock
{
    Task AcquireAsync(string resource, CancellationToken cancellationToken);
}
public sealed record FileStorageRequestDto(Guid? OwnerAccountId, string Category, string AccessLevel, string ContentType, string OriginalName);
public interface IFileStorage
{
    Task<string> SaveAsync(Stream content, FileStorageRequestDto request, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken);
}
