using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
namespace CarRental.Api.Modules.Account.Application;
public static class AccountPolicy
{
    public static string Email(string value)
    {
        var email=value.Trim().ToLowerInvariant();
        if(email.Length>254 || !new EmailAddressAttribute().IsValid(email)) throw new BusinessException("VALIDATION_ERROR",400);
        return email;
    }
    public static string Text(string? value,int max,bool required=false)
    {
        var text=value?.Trim()??"";
        if(text.Length>max || (required&&text.Length==0)) throw new BusinessException("VALIDATION_ERROR",400);
        return text;
    }
    public static void Password(string value)
    {
        if(value.Length is <8 or >128 || !value.Any(char.IsLetter) || !value.Any(char.IsDigit)) throw new BusinessException("PASSWORD_POLICY_INVALID",400);
    }
    public static byte[] Hash(string value)=>SHA256.HashData(Encoding.UTF8.GetBytes(value));
    public static string NewToken()=>Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static DateOnly LocalDate(DateTimeOffset time)=>DateOnly.FromDateTime(time.ToOffset(TimeSpan.FromHours(7)).DateTime);
    public static bool Adult(DateOnly? birth,DateOnly today)=>birth.HasValue && birth.Value<=today.AddYears(-18);
    public static bool ValidDocument(IdentityDocument? doc,DateOnly until,bool expiryRequired) => doc is {IsCurrent:true,DocumentStatus:DocumentStatus.Approved} &&
        (doc.ExpiresOn is null ? !expiryRequired : doc.ExpiresOn>=until);
    // Project baseline: passenger-car categories B/B2. B1 and OTHER need explicit reviewed policy.
    public static bool LicenseEligible(string? category,string vehicleType)=>(category is "B" or "B2") && (vehicleType is "SEDAN" or "HATCHBACK" or "SUV" or "MPV" or "PICKUP");
    public static VerificationStatus Verification(ApplicationUser user,IReadOnlyList<IdentityDocument> docs,DateTimeOffset now)
    {
        if(!user.EmailConfirmed) return VerificationStatus.Unverified;
        var day=LocalDate(now);var id=docs.SingleOrDefault(x=>x.IsCurrent&&x.DocumentType==IdentityDocumentType.NationalId);
        var license=docs.SingleOrDefault(x=>x.IsCurrent&&x.DocumentType==IdentityDocumentType.DriverLicense);
        if(id?.DocumentStatus==DocumentStatus.Rejected||license?.DocumentStatus==DocumentStatus.Rejected) return VerificationStatus.Rejected;
        if(docs.Any(x=>x.IsCurrent&&x.DocumentType!=IdentityDocumentType.Selfie&&(x.DocumentStatus==DocumentStatus.Expired||x.ExpiresOn<day))) return VerificationStatus.Expired;
        if(ValidDocument(id,day,false)&&ValidDocument(license,day,true)&&Adult(user.DateOfBirth,day)&&LicenseEligible(license!.LicenseCategory,"SEDAN")) return VerificationStatus.Verified;
        return docs.Any(x=>x.IsCurrent&&x.DocumentType!=IdentityDocumentType.Selfie)?VerificationStatus.Pending:VerificationStatus.Unverified;
    }
    public static string[] EffectiveRoles(AccountStatus status,VerificationStatus verification,IReadOnlyCollection<string> grants,bool emailConfirmed=true)
    {
        if(status!=AccountStatus.Active) return [];
        if(!emailConfirmed) return [RoleNames.Guest];
        if(grants.Contains(RoleNames.Admin)) return grants.Count==1?[RoleNames.Admin]:[];
        if(verification!=VerificationStatus.Verified||!grants.Contains(RoleNames.Renter))return [RoleNames.Guest];
        return grants.Contains(RoleNames.VehicleOwner)?[RoleNames.Renter,RoleNames.VehicleOwner]:[RoleNames.Renter];
    }
    public static void RequireVersion(byte[] version,string supplied)
    {
        if(Convert.ToBase64String(version)!=supplied)throw new BusinessException("VERSION_CONFLICT",409);
    }
}
