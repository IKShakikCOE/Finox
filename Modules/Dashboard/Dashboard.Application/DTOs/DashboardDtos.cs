namespace Dashboard.Application.DTOs;

public sealed record DashboardSummaryDto(
    decimal TotalBalance,
    decimal MonthlyIncome,
    decimal MonthlyExpense,
    decimal NetSavings,
    int SavingsRate,
    double BalanceChangePercent,
    double ExpenseChangePercent);

public sealed record AssetAllocationDto(
    string AssetClass,
    string Description,
    int Percentage,
    string ColorClass,
    string TextColorClass);

public sealed record TransactionCategoryBadgeDto(
    string Name,
    string? Icon,
    string? Color);

public sealed record RecentTransactionDto(
    int Id,
    string Title,
    string Description,
    TransactionCategoryBadgeDto? Category,
    decimal Amount,
    string Type,
    string Date);

public sealed record DashboardNotificationDto(
    int Id,
    string Type,
    string Title,
    string Message,
    string TimeGroup,
    string Icon,
    string BgClass,
    string IconClass);

public sealed record CashFlowPointDto(
    string Month,
    decimal Income,
    decimal Expense,
    decimal Savings);

public sealed record BudgetCategoryRefDto(
    Guid Id,
    string Name,
    string? Icon,
    string? Color,
    Guid? ParentId);

public sealed record BudgetHealthItemDto(
    Guid Id,
    Guid CategoryId,
    BudgetCategoryRefDto? Category,
    decimal AllocatedAmount,
    decimal Amount,
    decimal SpentAmount,
    decimal Spent,
    decimal Remaining,
    int Percentage,
    bool IsOverBudget,
    bool IsNearLimit,
    string Period);

public sealed record ParentCategoryRefDto(
    Guid Id,
    string Name,
    string? Icon);

public sealed record BudgetHealthGroupDto(
    ParentCategoryRefDto ParentCategory,
    IReadOnlyList<BudgetHealthItemDto> SubBudgets,
    decimal TotalAllocated,
    decimal TotalSpent,
    int Percentage,
    decimal Remaining,
    bool IsOverBudget,
    bool IsNearLimit);

public sealed record CategorySpendingItemDto(
    string Category,
    decimal Amount,
    int Percentage,
    string Color);

public sealed record SpendingByCategoryDto(
    decimal TotalSpent,
    IReadOnlyList<CategorySpendingItemDto> Items);

public sealed record FinancialNewsItemDto(
    Guid Id,
    string Title,
    string Category,
    string? PublishedAt,
    string? Date,
    string? Excerpt,
    string? Summary,
    int ReadTimeMinutes);

public sealed record TopCampaignDto(
    Guid Id,
    string Name,
    string PlatformName,
    decimal Roas,
    string Status);

public sealed record InvestmentPerformanceDto(
    decimal TotalSpent,
    decimal TotalRevenue,
    double OverallROAS,
    IReadOnlyList<TopCampaignDto> TopCampaigns);

public sealed record TopFundDto(
    Guid Id,
    string Name,
    string AmcName,
    decimal ReturnRate1Y,
    string RiskLevel);

public sealed record PortfolioOverviewDto(
    int GrowthCount,
    int BalancedCount,
    int FixedIncomeCount,
    IReadOnlyList<TopFundDto> TopFunds,
    decimal BestFDRRate,
    bool HasData);

public sealed record UpcomingEventDto(
    Guid Id,
    string Title,
    string Date,
    string? Time,
    string Type,
    string? Description,
    string? Color);
