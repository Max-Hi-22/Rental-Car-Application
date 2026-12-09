using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Modules.Account.Infrastructure;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Errors;
using CarRental.Api.Shared.Security;
using Xunit;
namespace CarRental.UnitTests;
public sealed class AccountPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026,12,9,8,0,0,TimeSpan.Zero);
    private static readonly DateOnly Today=new(2026,12,9);
    private static ApplicationUser User()=>new(){EmailConfirmed=true,DateOfBirth=new DateOnly(2000,1,1)};
    private static IdentityDocument[] Docs()=>[new(){DocumentType=IdentityDocumentType.NationalId,DocumentStatus=DocumentStatus.Approved},new(){DocumentType=IdentityDocumentType.DriverLicense,DocumentStatus=DocumentStatus.Approved,ExpiresOn=Today,LicenseCategory="B"}];
    [Theory][InlineData(" User@Example.com ","user@example.com")][InlineData("X@EXAMPLE.COM","x@example.com")]
    public void EmailNormalized(string input,string expected)=>Assert.Equal(expected,AccountPolicy.Email(input));
    [Theory][InlineData("abc12345",true)][InlineData("12345678",false)][InlineData("abcdefgh",false)][InlineData("a1",false)]
    public void PasswordPolicy(string input,bool ok){if(ok)AccountPolicy.Password(input);else Assert.Throws<BusinessException>(()=>AccountPolicy.Password(input));}
    [Fact] public void TwoApprovedDocumentsAreRequired(){var docs=Docs();Assert.Equal(VerificationStatus.Verified,AccountPolicy.Verification(User(),docs,Now));Assert.Equal(VerificationStatus.Pending,AccountPolicy.Verification(User(),[docs[0]],Now));}
    [Fact] public void EmailRequired(){var u=User();u.EmailConfirmed=false;Assert.Equal(VerificationStatus.Unverified,AccountPolicy.Verification(u,Docs(),Now));}
    [Fact] public void AgeBoundary(){Assert.True(AccountPolicy.Adult(Today.AddYears(-18),Today));Assert.False(AccountPolicy.Adult(Today.AddYears(-18).AddDays(1),Today));}
    [Fact] public void ExpiryIsInclusiveVietnamDate(){var doc=Docs()[1];Assert.True(AccountPolicy.ValidDocument(doc,Today,true));Assert.False(AccountPolicy.ValidDocument(doc,Today.AddDays(1),true));Assert.Equal(Today.AddDays(1),AccountPolicy.LocalDate(new DateTimeOffset(2026,12,9,17,0,0,TimeSpan.Zero)));}
    [Fact] public void ReplacedDocumentNotEligible(){var docs=Docs();docs[1].IsCurrent=false;Assert.Equal(VerificationStatus.Pending,AccountPolicy.Verification(User(),docs,Now));}
    [Fact] public void ExpiredDocumentRemovesEffectiveRole(){var docs=Docs();docs[1].ExpiresOn=Today.AddDays(-1);var verification=AccountPolicy.Verification(User(),docs,Now);Assert.Equal(VerificationStatus.Expired,verification);Assert.Equal(new[]{RoleNames.Guest},AccountPolicy.EffectiveRoles(AccountStatus.Active,verification,new[]{RoleNames.Renter,RoleNames.VehicleOwner}));}
    [Fact] public void OwnerRetainsRenterWhenVerified()=>Assert.Equal(new[]{RoleNames.Renter,RoleNames.VehicleOwner},AccountPolicy.EffectiveRoles(AccountStatus.Active,VerificationStatus.Verified,new[]{RoleNames.Renter,RoleNames.VehicleOwner}));
    [Fact] public void LockedHasNoRoles()=>Assert.Empty(AccountPolicy.EffectiveRoles(AccountStatus.Locked,VerificationStatus.Verified,new[]{RoleNames.Renter}));
    [Fact] public void AdminCannotCombineWithRenter()=>Assert.Empty(AccountPolicy.EffectiveRoles(AccountStatus.Active,VerificationStatus.Verified,new[]{RoleNames.Admin,RoleNames.Renter}));
    [Fact] public void AdminAloneDoesNotNeedDocuments()=>Assert.Equal(new[]{RoleNames.Admin},AccountPolicy.EffectiveRoles(AccountStatus.Active,VerificationStatus.Unverified,new[]{RoleNames.Admin}));
    [Theory][InlineData("B","SEDAN",true)][InlineData("B2","SUV",true)][InlineData("B1","SEDAN",false)][InlineData("B","OTHER",false)]
    public void LicenseConservativeBaseline(string category,string vehicle,bool expected)=>Assert.Equal(expected,AccountPolicy.LicenseEligible(category,vehicle));
    [Fact] public void ActionTokenHas256BitsAndStoredHash(){var raw=AccountPolicy.NewToken();Assert.Equal(64,raw.Length);Assert.Equal(32,AccountPolicy.Hash(raw).Length);Assert.NotEqual(raw,AccountPolicy.NewToken());}
    [Fact] public void PrivateFileMagic(){Assert.Equal("application/pdf",AccountFileStorage.Detect("%PDF-1.7"u8.ToArray()));Assert.Null(AccountFileStorage.Detect("<svg/>"u8.ToArray()));}
    [Fact] public void RowVersionMismatchThrows()=>Assert.Throws<BusinessException>(()=>AccountPolicy.RequireVersion([1,2],"AwQ="));
}
