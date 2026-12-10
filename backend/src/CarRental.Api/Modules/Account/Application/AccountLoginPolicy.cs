namespace CarRental.Api.Modules.Account.Application;

public static class AccountLoginPolicy
{
    // Short local cooldown for repeated QA sign-ins; production remains unchanged.
    public static TimeSpan Window(bool development) =>
        development ? TimeSpan.FromSeconds(10) : TimeSpan.FromMinutes(15);
}
