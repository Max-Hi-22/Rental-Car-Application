using CarRental.Api.Shared.Errors;
namespace CarRental.Api.Modules.Account.Infrastructure;
// Scoped to identity documents; no static-file exposure and no duplicate shared IFileStorage registration.
public sealed class AccountFileStorage
{
    private static string Root => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".car-rental","identity-files");
    private static string PathFor(string key)
    {
        if(!Guid.TryParseExact(key,"N",out _))throw new BusinessException("FILE_NOT_FOUND",404);
        return Path.Combine(Root,key);
    }
    public static string? Detect(byte[] bytes)
    {
        var span=bytes.AsSpan();
        if(span.StartsWith(new byte[]{0xff,0xd8,0xff}))return "image/jpeg";
        if(span.StartsWith(new byte[]{137,80,78,71,13,10,26,10}))return "image/png";
        if(span.StartsWith("%PDF-"u8))return "application/pdf";
        return null;
    }
    public async Task WriteAsync(string key,byte[] content,CancellationToken ct)
    {
        Directory.CreateDirectory(Root);await using var stream=new FileStream(PathFor(key),FileMode.CreateNew,FileAccess.Write,FileShare.None);await stream.WriteAsync(content,ct);
    }
    public Stream Read(string key)
    {
        var path=PathFor(key);if(!File.Exists(path))throw new BusinessException("FILE_NOT_FOUND",404);
        return File.OpenRead(path);
    }
    public void Delete(string key)=>File.Delete(PathFor(key));
}
