namespace CarRental.Api.Modules.Payment.Domain;

public enum BalanceReminderStage
{
    None,
    Reminder,
    Overdue
}

// Pure rule: which reminder is due for an unpaid remaining balance.
public static class BalanceReminderPolicy
{
    public static readonly TimeSpan ReminderAfter = TimeSpan.FromHours(24);
    public static readonly TimeSpan OverdueAfter = PaymentStatusPolicy.RemainingOverdueAfter;

    public static BalanceReminderStage GetStage(DateTimeOffset completedAt, DateTimeOffset now)
    {
        var elapsed = now - completedAt;
        if (elapsed >= OverdueAfter) return BalanceReminderStage.Overdue;
        if (elapsed >= ReminderAfter) return BalanceReminderStage.Reminder;
        return BalanceReminderStage.None;
    }
}