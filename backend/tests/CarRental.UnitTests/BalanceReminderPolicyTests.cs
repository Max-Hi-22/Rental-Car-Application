using CarRental.Api.Modules.Payment.Domain;
using Xunit;

public class BalanceReminderPolicyTests
{
    private static readonly DateTimeOffset Completed = new(2026, 12, 15, 1, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData(23, BalanceReminderStage.None)]
    [InlineData(24, BalanceReminderStage.Reminder)]
    [InlineData(71, BalanceReminderStage.Reminder)]
    [InlineData(72, BalanceReminderStage.Overdue)]
    [InlineData(100, BalanceReminderStage.Overdue)]
    public void GetStage_WhenHoursPass_ReturnsExpectedStage(int hours, BalanceReminderStage expected)
        => Assert.Equal(expected, BalanceReminderPolicy.GetStage(Completed, Completed.AddHours(hours)));
}