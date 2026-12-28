namespace Tracker.Domain;

public enum FlowType
{
    INCOME,
    EXPENSE,
    TRANSFER
}

public enum RecurringFrequency
{
    DAILY,
    WEEKLY,
    MONTHLY,
    YEARLY
}

public enum AccountType
{
    CASH,
    BANK,
    CREDIT_CARD,
    MOBILE_BANKING
}

public enum PaymentMethod
{
    CASH,
    BANK,
    MOBILE_BANKING,
    CREDIT_CARD
}

public enum BudgetPeriod
{
    WEEKLY,
    MONTHLY,
    YEARLY,
    CUSTOM
}

public enum GoalStatus
{
    IN_PROGRESS,
    COMPLETED,
    PAUSED,
    CANCELLED,
    ABANDONED
}

public enum GoalContributionType
{
    DEPOSIT,
    WITHDRAWAL
}

public enum SubscriptionStatus
{
    ACTIVE,
    PAUSED,
    CANCELLED
}

public enum BillingCycle
{
    WEEKLY,
    MONTHLY,
    YEARLY
}

public enum DebtType
{
    LENT,
    BORROWED
}

public enum DebtStatus
{
    UNPAID,
    PARTIAL,
    SETTLED
}

public enum NoteCategory
{
    GENERAL,
    TAX,
    LOAN,
    AGREEMENT
}

public enum NotePriority
{
    HIGH,
    MEDIUM,
    LOW
}
