using CarRental.Api.Modules.Account.Application;
using CarRental.Api.Modules.Account.Domain;
using CarRental.Api.Shared.Contracts.Enums;
using CarRental.Api.Shared.Security;
using Xunit;

namespace CarRental.UnitTests;

public sealed class AccountEmailOtpTests
{
    private static readonly DateTimeOffset Now = new(2026,12,9,8,0,0,TimeSpan.Zero);
    private static readonly byte[] Key = Enumerable.Repeat((byte)42,32).ToArray();
    private static AccountActionToken Token()
    {
        var token=new AccountActionToken{AccountId=Guid.NewGuid(),Purpose="EMAIL_VERIFY",CreatedAt=Now,ExpiresAt=Now+EmailOtpPolicy.Lifetime};
        token.TokenHash=EmailOtpPolicy.Hash(Key,token.Id,token.AccountId,"012345");return token;
    }
    [Fact] public void GeneratedCodesHaveSixAsciiDigits()=>Assert.True(EmailOtpPolicy.IsCode(EmailOtpPolicy.Generate()));
    [Theory][InlineData("12345")][InlineData("1234567")][InlineData("１２３４５６")][InlineData("abcdef")]
    public void InvalidCodeFormats(string code)=>Assert.False(EmailOtpPolicy.IsCode(code));
    [Fact] public void LeadingZeroAndSingleUse(){var t=Token();Assert.True(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));Assert.False(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));}
    [Fact] public void ExactExpiryRejected()=>Assert.False(EmailOtpPolicy.TryConsume(Token(),"012345",Key,Now.AddMinutes(5)));
    [Fact] public void FiveWrongAttemptsInvalidateCode(){var t=Token();for(var i=0;i<5;i++)Assert.False(EmailOtpPolicy.TryConsume(t,"999999",Key,Now));Assert.Equal(5,t.FailedAttempts);Assert.NotNull(t.UsedAt);Assert.False(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));}
    [Fact] public void DifferentAccountOrIssuanceHasDifferentHash(){var t=Token();Assert.False(t.TokenHash.SequenceEqual(EmailOtpPolicy.Hash(Key,Guid.NewGuid(),t.AccountId,"012345")));Assert.False(t.TokenHash.SequenceEqual(EmailOtpPolicy.Hash(Key,t.Id,Guid.NewGuid(),"012345")));}
    [Fact] public void ChangeEmailCodeIsSingleUse(){var t=Token();t.Purpose="EMAIL_CHANGE";Assert.True(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));Assert.False(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));}
    [Fact] public void ChangeEmailWrongAttemptsInvalidateCode(){var t=Token();t.Purpose="EMAIL_CHANGE";for(var i=0;i<5;i++)Assert.False(EmailOtpPolicy.TryConsume(t,"999999",Key,Now));Assert.False(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));}
    [Fact] public void WrongPurposeCannotBeConsumed(){var t=Token();t.Purpose="PASSWORD_RESET";Assert.False(EmailOtpPolicy.TryConsume(t,"012345",Key,Now));}
    [Fact] public void UnverifiedAccountStaysGuestEvenWithRenterGrant()=>Assert.Equal(new[]{RoleNames.Guest},AccountPolicy.EffectiveRoles(AccountStatus.Active,VerificationStatus.Unverified,new[]{RoleNames.Renter,RoleNames.VehicleOwner}));
    [Fact] public void UnconfirmedAdminGrantCannotElevateGuest()=>Assert.Equal(new[]{RoleNames.Guest},AccountPolicy.EffectiveRoles(AccountStatus.Active,VerificationStatus.Unverified,new[]{RoleNames.Admin},false));
    [Theory][InlineData("EMAIL_VERIFY",5)][InlineData("PASSWORD_RESET",30)][InlineData("EMAIL_CHANGE",5)]
    public void MailContentUsesCorrectLifetime(string purpose,int minutes){var mail=AccountEmailContent.Build(purpose,"demo-code");Assert.Contains("demo-code",mail.Body);Assert.Contains($"{minutes} phút",mail.Body);}
}
