using CarRental.Api.Shared.Errors;
namespace CarRental.Api.Modules.Account.Application;
// Development-only email delivery to a directory outside the checkout. No HTTP preview or logging.
public sealed class AccountMailSink(IWebHostEnvironment environment,IConfiguration configuration)
{
    public string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".car-rental","mail");
    public void RequireEnabled()
    {
        if(!environment.IsDevelopment()||!configuration.GetValue<bool>("Account:EnableDevMailSink"))throw new BusinessException("EMAIL_DELIVERY_UNAVAILABLE",503);
    }
    public async Task DeliverAsync(string email,string purpose,string token,CancellationToken ct)
    {
        RequireEnabled();Directory.CreateDirectory(DirectoryPath);
        await File.WriteAllTextAsync(Path.Combine(DirectoryPath,$"{Guid.NewGuid():N}.txt"),$"DEVELOPMENT ONLY\nTo: {email}\nPurpose: {purpose}\nToken: {token}\nExpires in {((purpose is "EMAIL_VERIFY" or "EMAIL_CHANGE") ? 5 : 30)} minutes.\n",ct);
    }
}
