using Dashboard.Application.DTOs;
using Dashboard.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Dashboard.API.Controllers;

/// <summary>Thin read-only controller delegating all dashboard queries to <see cref="IDashboardService"/>.</summary>
[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService)
    {
        _dashboardService = dashboardService;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken ct)
        => Ok(await _dashboardService.GetSummaryAsync(ct));

    [HttpGet("recent-transactions")]
    public async Task<ActionResult<IReadOnlyList<RecentTransactionDto>>> GetRecentTransactions(CancellationToken ct)
        => Ok(await _dashboardService.GetRecentTransactionsAsync(ct));

    [HttpGet("budget-health")]
    public async Task<ActionResult<IReadOnlyList<BudgetHealthGroupDto>>> GetBudgetHealth(CancellationToken ct)
        => Ok(await _dashboardService.GetBudgetHealthAsync(ct));

    [HttpGet("cashflow")]
    public async Task<ActionResult<IReadOnlyList<CashFlowPointDto>>> GetCashFlow(CancellationToken ct)
        => Ok(await _dashboardService.GetCashFlowAsync(ct));

    [HttpGet("asset-allocations")]
    public async Task<ActionResult<IReadOnlyList<AssetAllocationDto>>> GetAllocations(CancellationToken ct)
        => Ok(await _dashboardService.GetAllocationsAsync(ct));

    [HttpGet("notifications")]
    public async Task<ActionResult<IReadOnlyList<DashboardNotificationDto>>> GetNotifications(CancellationToken ct)
        => Ok(await _dashboardService.GetNotificationsAsync(ct));

    [HttpGet("upcoming-events")]
    public async Task<ActionResult<IReadOnlyList<UpcomingEventDto>>> GetUpcomingEvents(CancellationToken ct)
        => Ok(await _dashboardService.GetUpcomingEventsAsync(ct));

    [HttpGet("investment-performance")]
    public async Task<ActionResult<InvestmentPerformanceDto>> GetInvestmentSummary(CancellationToken ct)
        => Ok(await _dashboardService.GetInvestmentPerformanceAsync(ct));

    [HttpGet("portfolio-overview")]
    public async Task<ActionResult<PortfolioOverviewDto>> GetPortfolioOverview(CancellationToken ct)
        => Ok(await _dashboardService.GetPortfolioOverviewAsync(ct));

    [HttpGet("financial-news")]
    public async Task<ActionResult<IReadOnlyList<FinancialNewsItemDto>>> GetNews(CancellationToken ct)
        => Ok(await _dashboardService.GetFinancialNewsAsync(ct));

    [HttpGet("spending-by-category")]
    public async Task<ActionResult<SpendingByCategoryDto>> GetSpendingByCategory(CancellationToken ct)
        => Ok(await _dashboardService.GetSpendingByCategoryAsync(ct));
}
