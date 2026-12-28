using Dashboard.Application.DTOs;

namespace Dashboard.Application.Interfaces;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct);
    Task<IReadOnlyList<RecentTransactionDto>> GetRecentTransactionsAsync(CancellationToken ct);
    Task<IReadOnlyList<BudgetHealthGroupDto>> GetBudgetHealthAsync(CancellationToken ct);
    Task<IReadOnlyList<CashFlowPointDto>> GetCashFlowAsync(CancellationToken ct);
    Task<IReadOnlyList<AssetAllocationDto>> GetAllocationsAsync(CancellationToken ct);
    Task<IReadOnlyList<DashboardNotificationDto>> GetNotificationsAsync(CancellationToken ct);
    Task<IReadOnlyList<UpcomingEventDto>> GetUpcomingEventsAsync(CancellationToken ct);
    Task<InvestmentPerformanceDto> GetInvestmentPerformanceAsync(CancellationToken ct);
    Task<PortfolioOverviewDto> GetPortfolioOverviewAsync(CancellationToken ct);
    Task<IReadOnlyList<FinancialNewsItemDto>> GetFinancialNewsAsync(CancellationToken ct);
    Task<SpendingByCategoryDto> GetSpendingByCategoryAsync(CancellationToken ct);
}
