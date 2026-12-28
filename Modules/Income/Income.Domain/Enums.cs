namespace Income.Domain;

public enum IncomeCategory
{
    EMPLOYMENT,
    FIXED_INCOME,
    AGRICULTURE,
    REAL_ESTATE,
    CAPITAL_MARKETS,
    BUSINESS_FREELANCE,
    INSURANCE,
    OTHER
}

public enum IncomeFrequency
{
    MONTHLY,
    QUARTERLY,
    HALF_YEARLY,
    YEARLY,
    ONE_TIME
}

public enum IncomeStatus
{
    ACTIVE,
    MATURED,
    COMPLETED,
    PENDING
}
