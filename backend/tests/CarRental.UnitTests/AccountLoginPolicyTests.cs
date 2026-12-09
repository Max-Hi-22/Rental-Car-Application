using CarRental.Api.Modules.Account.Application;

namespace CarRental.UnitTests;

public sealed class AccountLoginPolicyTests
{
    [Theory]
    [InlineData(true, 10)]
    [InlineData(false, 900)]
    public void CooldownDependsOnEnvironment(bool development, int seconds)
    {
        Assert.Equal(TimeSpan.FromSeconds(seconds), AccountLoginPolicy.Window(development));
    }
}
