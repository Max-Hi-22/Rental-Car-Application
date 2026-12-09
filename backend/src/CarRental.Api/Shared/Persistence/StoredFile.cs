namespace CarRental.Api.Shared.Persistence;
public sealed class StoredFile
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? OwnerAccountId { get; set; }
    public string StorageKey { get; set; } = string.Empty;
    public string AccessLevel { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }
    public byte[] Sha256 { get; set; } = [];
    public string OriginalName { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
