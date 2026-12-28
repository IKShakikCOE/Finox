using Finox.Shared.Domain;
using Tracker.Domain;
using Tracker.Infrastructure.Persistence;
using Bank.Infrastructure.Persistence;
using MutualFunds.Infrastructure.Persistence;
using News.Infrastructure.Persistence;
using Investment.Infrastructure.Persistence;
using Investment.Domain;
using Calendar.Infrastructure.Persistence;
using Calendar.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.API.Controllers;

/// <summary>Aggregated dashboard data for the current user from database.</summary>
[ApiController]
[Route("api/dashboard")]
public sealed class DashboardController : ControllerBase
{
    private readonly TrackerDbContext _db;
    private readonly BankDbContext _bankDb;
    private readonly MutualFundsDbContext _mutualFundsDb;
    private readonly NewsDbContext _newsDb;
    private readonly InvestmentDbContext _investmentDb;
    private readonly CalendarDbContext _calendarDb;
    private readonly ICurrentUser _user;

    public DashboardController(
        TrackerDbContext db,
        BankDbContext bankDb,
        MutualFundsDbContext mutualFundsDb,
        NewsDbContext newsDb,
        InvestmentDbContext investmentDb,
        CalendarDbContext calendarDb,
        ICurrentUser user)
    {
        _db = db;
        _bankDb = bankDb;
        _mutualFundsDb = mutualFundsDb;
        _newsDb = newsDb;
        _investmentDb = investmentDb;
        _calendarDb = calendarDb;
        _user = user;
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        var summary = await ComputeSummaryAsync(ct);
        return Ok(summary);
    }

    [HttpGet("recent-transactions")]
    public async Task<IActionResult> GetRecentTransactions(CancellationToken ct)
    {
        var transactions = await ComputeRecentTransactionsAsync(ct);
        return Ok(transactions);
    }

    [HttpGet("budget-health")]
    public async Task<IActionResult> GetBudgetHealth(CancellationToken ct)
    {
        var budgetHealth = await ComputeBudgetHealthAsync(ct);
        return Ok(budgetHealth);
    }

    [HttpGet("cashflow")]
    public async Task<IActionResult> GetCashFlow(CancellationToken ct)
    {
        var cashFlow = await ComputeCashFlowAsync(ct);
        return Ok(cashFlow);
    }

    [HttpGet("asset-allocations")]
    public async Task<IActionResult> GetAllocations(CancellationToken ct)
    {
        var allocations = await ComputeAllocationsAsync(ct);
        return Ok(allocations);
    }

    [HttpGet("notifications")]
    public async Task<IActionResult> GetNotifications(CancellationToken ct)
    {
        var notifications = await ComputeNotificationsAsync(ct);
        return Ok(notifications);
    }

    [HttpGet("upcoming-events")]
    public async Task<IActionResult> GetUpcomingEvents(CancellationToken ct)
    {
        var events = await ComputeUpcomingEventsAsync(ct);
        return Ok(events);
    }

    [HttpGet("investment-performance")]
    public async Task<IActionResult> GetInvestmentSummary(CancellationToken ct)
    {
        var summary = await ComputeInvestmentSummaryAsync(ct);
        return Ok(summary);
    }

    [HttpGet("portfolio-overview")]
    public async Task<IActionResult> GetPortfolioOverview(CancellationToken ct)
    {
        var overview = await ComputePortfolioOverviewAsync(ct);
        return Ok(overview);
    }

    [HttpGet("financial-news")]
    public async Task<IActionResult> GetNews(CancellationToken ct)
    {
        var news = await ComputeNewsAsync(ct);
        return Ok(news);
    }

    [HttpGet("spending-by-category")]
    public async Task<IActionResult> GetSpendingByCategory(CancellationToken ct)
    {
        var spending = await ComputeSpendingByCategoryAsync(ct);
        return Ok(spending);
    }

    // ─── Private Helper Calculations ──────────────────────────────────────────

    private async Task<object> ComputeSummaryAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);
        var lastMonthEnd = monthStart.AddDays(-1);

        var accounts = await _db.Set<Account>().AsNoTracking().ToListAsync(ct);
        var transactions = await _db.Set<Transaction>().AsNoTracking().ToListAsync(ct);

        // Use account balances as the source of truth when accounts exist so opening balances stay accurate.
        var totalBalance = accounts.Count > 0
            ? accounts.Sum(a => a.Balance)
            : transactions.Where(t => t.Type == FlowType.INCOME).Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
              - transactions.Where(t => t.Type == FlowType.EXPENSE).Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount);

        var monthlyIncome = transactions
            .Where(t => t.Type == FlowType.INCOME && t.Date >= monthStart && t.Date <= now)
            .Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount);
        var monthlyExpense = transactions
            .Where(t => t.Type == FlowType.EXPENSE && t.Date >= monthStart && t.Date <= now)
            .Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount);

        var lastMonthExpense = transactions
            .Where(t => t.Type == FlowType.EXPENSE && t.Date >= lastMonthStart && t.Date <= lastMonthEnd)
            .Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount);

        var netSavings = monthlyIncome - monthlyExpense;
        var savingsRate = monthlyIncome > 0 ? (int)(netSavings * 100 / monthlyIncome) : 0;
        var expenseChangePercent = lastMonthExpense > 0 
            ? Math.Round((double)((monthlyExpense - lastMonthExpense) / lastMonthExpense * 100), 1) 
            : 0;
        var balanceChangePercent = totalBalance != 0 
            ? Math.Round((double)(netSavings * 100 / totalBalance), 1) 
            : 0;

        return new
        {
            totalBalance,
            monthlyIncome,
            monthlyExpense,
            netSavings,
            savingsRate,
            balanceChangePercent,
            expenseChangePercent
        };
    }

    private async Task<object> ComputeAllocationsAsync(CancellationToken ct)
    {
        var accounts = await _db.Set<Account>().AsNoTracking().ToListAsync(ct);
        var totalBalance = accounts.Sum(a => a.Balance);
        var totalPositiveBalance = accounts.Where(a => a.Balance > 0).Sum(a => a.Balance);
        if (totalPositiveBalance == 0) totalPositiveBalance = totalBalance > 0 ? totalBalance : 1;

        var accountGroupInfo = new Dictionary<AccountType, (string Color, string TextColor)>
        {
            { AccountType.BANK, ("bg-blue-500", "text-blue-500") },
            { AccountType.MOBILE_BANKING, ("bg-emerald-500", "text-emerald-500") },
            { AccountType.CASH, ("bg-amber-500", "text-amber-500") },
            { AccountType.CREDIT_CARD, ("bg-purple-500", "text-purple-500") }
        };

        var allocations = accounts
            .Select(a =>
            {
                var pct = (int)Math.Round((a.Balance / totalPositiveBalance) * 100);
                var info = accountGroupInfo.TryGetValue(a.Type, out var val) 
                    ? val 
                    : (Color: "bg-indigo-500", TextColor: "text-indigo-500");

                var typeName = a.Type.ToString().Replace("_", " ");
                typeName = char.ToUpper(typeName[0]) + typeName.Substring(1).ToLower();

                return new
                {
                    assetClass = a.Name,
                    description = $"{typeName} - ৳ {a.Balance:N0}",
                    percentage = Math.Max(0, pct),
                    colorClass = info.Color,
                    textColorClass = info.TextColor
                };
            })
            .OrderByDescending(a => a.percentage)
            .ToList();

        return allocations;
    }

    private async Task<object> ComputeRecentTransactionsAsync(CancellationToken ct)
    {
        var transactions = await _db.Set<Transaction>().AsNoTracking().Include(t => t.Category).ToListAsync(ct);

        return transactions
            .OrderByDescending(t => t.Date)
            .Take(10)
            .Select((t, i) => new
            {
                id = i + 1,
                title = t.Title,
                description = t.Title,
                category = t.Category != null ? new { name = t.Category.Name, icon = t.Category.Icon, color = t.Category.Color } : null,
                amount = t.Amount,
                type = t.Type.ToString().ToUpperInvariant(),
                date = t.Date.ToString("yyyy-MM-dd")
            })
            .ToList();
    }

    private async Task<object> ComputeNotificationsAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);
        var lastMonthEnd = monthStart.AddDays(-1);

        var transactions = await _db.Set<Transaction>().AsNoTracking().ToListAsync(ct);
        var budgets = await _db.Set<Budget>().AsNoTracking().Include(b => b.Category).ToListAsync(ct);

        var monthlyIncome = transactions.Where(t => t.Type == FlowType.INCOME && t.Date >= monthStart && t.Date <= now).Sum(t => t.Amount);
        var monthlyExpense = transactions.Where(t => t.Type == FlowType.EXPENSE && t.Date >= monthStart && t.Date <= now).Sum(t => t.Amount);
        var lastMonthIncome = transactions.Where(t => t.Type == FlowType.INCOME && t.Date >= lastMonthStart && t.Date <= lastMonthEnd).Sum(t => t.Amount);
        var lastMonthExpense = transactions.Where(t => t.Type == FlowType.EXPENSE && t.Date >= lastMonthStart && t.Date <= lastMonthEnd).Sum(t => t.Amount);

        var netSavings = monthlyIncome - monthlyExpense;
        var lastMonthNetSavings = lastMonthIncome - lastMonthExpense;
        var savingsRate = monthlyIncome > 0 ? (int)(netSavings * 100 / monthlyIncome) : 0;
        var lastMonthSavingsRate = lastMonthIncome > 0 ? (int)(lastMonthNetSavings * 100 / lastMonthIncome) : 0;

        var notificationsList = new List<object>();
        int notifId = 1;

        foreach (var b in budgets.Where(b => b.IsActive && b.AllocatedAmount > 0))
        {
            var spent = transactions
                .Where(t => t.CategoryId == b.CategoryId && t.Type == FlowType.EXPENSE && t.Date >= monthStart && t.Date <= now)
                .Sum(t => t.Amount);

            var pct = (int)(spent / b.AllocatedAmount * 100);
            var categoryName = b.Category?.Name ?? "Category";

            if (spent > b.AllocatedAmount)
            {
                notificationsList.Add(new
                {
                    id = notifId++,
                    type = "budget",
                    title = "Budget Exceeded",
                    message = $"You have exceeded your {categoryName} budget by ৳ {spent - b.AllocatedAmount:N0}.",
                    timeGroup = "TODAY",
                    icon = "pi pi-exclamation-triangle",
                    bgClass = "bg-red-100 dark:bg-red-400/10",
                    iconClass = "text-red-500"
                });
            }
            else if (pct >= (b.AlertThreshold ?? 80))
            {
                notificationsList.Add(new
                {
                    id = notifId++,
                    type = "budget",
                    title = "Near Budget Limit",
                    message = $"{categoryName} budget is at {pct}% capacity.",
                    timeGroup = "TODAY",
                    icon = "pi pi-info-circle",
                    bgClass = "bg-yellow-100 dark:bg-yellow-400/10",
                    iconClass = "text-yellow-500"
                });
            }
        }

        if (savingsRate > lastMonthSavingsRate && monthlyIncome > 0)
        {
            notificationsList.Add(new
            {
                id = notifId++,
                type = "analytics",
                title = "Savings Insight",
                message = $"Your net savings rate ({savingsRate}%) increased compared to last month ({lastMonthSavingsRate}%).",
                timeGroup = "LAST WEEK",
                icon = "pi pi-arrow-up",
                bgClass = "bg-green-100 dark:bg-green-400/10",
                iconClass = "text-green-500"
            });
        }

        return notificationsList;
    }

    private async Task<object> ComputeCashFlowAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var transactions = await _db.Set<Transaction>().AsNoTracking().ToListAsync(ct);

        return Enumerable.Range(0, 6).Select(i =>
        {
            var targetMonthDate = now.AddMonths(-5 + i);
            var mStart = new DateOnly(targetMonthDate.Year, targetMonthDate.Month, 1);
            var mEnd = new DateOnly(targetMonthDate.Year, targetMonthDate.Month, DateTime.DaysInMonth(targetMonthDate.Year, targetMonthDate.Month));

            var mIncome = transactions
                .Where(t => t.Type == FlowType.INCOME && t.Date >= mStart && t.Date <= mEnd)
                .Sum(t => t.Amount);

            var mExpense = transactions
                .Where(t => t.Type == FlowType.EXPENSE && t.Date >= mStart && t.Date <= mEnd)
                .Sum(t => t.Amount);

            return new
            {
                month = targetMonthDate.ToString("MMM"),
                income = mIncome,
                expense = mExpense,
                savings = mIncome - mExpense
            };
        }).ToList();
    }

    private async Task<object> ComputeBudgetHealthAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);

        var budgets = await _db.Set<Budget>().AsNoTracking().Include(b => b.Category).ToListAsync(ct);
        var categories = await _db.Set<Category>().AsNoTracking().ToListAsync(ct);
        var transactions = await _db.Set<Transaction>().AsNoTracking()
            .Where(t => t.Type == FlowType.EXPENSE && t.Date >= monthStart && t.Date <= now)
            .ToListAsync(ct);

        var budgetVsActual = budgets.Where(b => b.IsActive).Select(budget =>
        {
            var category = budget.Category ?? categories.FirstOrDefault(c => c.Id == budget.CategoryId);
            var categoryIds = new List<Guid> { budget.CategoryId };
            var children = categories.Where(c => c.ParentId == budget.CategoryId).Select(c => c.Id);
            categoryIds.AddRange(children);

            var periodStart = budget.StartDate ?? budget.Period switch
            {
                BudgetPeriod.WEEKLY => now.AddDays(-(((int)now.DayOfWeek + 1) % 7)),
                BudgetPeriod.YEARLY => new DateOnly(now.Year, 1, 1),
                _ => monthStart
            };
            var periodEnd = budget.EndDate ?? now;

            var spent = transactions
                .Where(t => t.CategoryId != null && categoryIds.Contains(t.CategoryId.Value) && t.Date >= periodStart && t.Date <= periodEnd)
                .Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount);

            var percentage = budget.AllocatedAmount > 0 ? (int)Math.Round((double)(spent / budget.AllocatedAmount * 100)) : 0;
            var remaining = budget.AllocatedAmount - spent;
            var isOverBudget = spent > budget.AllocatedAmount;
            var isNearLimit = !isOverBudget && (budget.AlertThreshold.HasValue ? percentage >= budget.AlertThreshold.Value : percentage >= 80);

            return new
            {
                id = budget.Id,
                categoryId = budget.CategoryId,
                category = category != null ? new { id = category.Id, name = category.Name, icon = category.Icon, color = category.Color, parentId = category.ParentId } : null,
                allocatedAmount = budget.AllocatedAmount,
                amount = budget.AllocatedAmount,
                spentAmount = spent,
                spent,
                remaining,
                percentage,
                isOverBudget,
                isNearLimit,
                period = budget.Period.ToString()
            };
        }).ToList();

        var groups = new List<object>();
        var groupedByCategory = budgetVsActual
            .Where(b => b.category != null)
            .GroupBy(b =>
            {
                var parentId = b.category!.parentId;
                var parentCat = parentId != null ? categories.FirstOrDefault(c => c.Id == parentId) : null;
                return parentCat ?? categories.FirstOrDefault(c => c.Id == b.categoryId) ?? new Category { Id = b.categoryId, Name = "Other" };
            });

        foreach (var group in groupedByCategory)
        {
            var parentCat = group.Key;
            var subBudgets = group.ToList();
            var totalAllocated = subBudgets.Sum(b => b.allocatedAmount);
            var totalSpent = subBudgets.Sum(b => b.spent);
            var pct = totalAllocated > 0 ? (int)Math.Round((double)(totalSpent / totalAllocated * 100)) : 0;
            var isOver = totalSpent > totalAllocated;
            var isNear = !isOver && pct >= 80;

            groups.Add(new
            {
                parentCategory = new { id = parentCat.Id, name = parentCat.Name, icon = parentCat.Icon },
                subBudgets,
                totalAllocated,
                totalSpent,
                percentage = pct,
                remaining = totalAllocated - totalSpent,
                isOverBudget = isOver,
                isNearLimit = isNear
            });
        }

        return groups;
    }

    private async Task<object> ComputeSpendingByCategoryAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);

        var transactions = await _db.Set<Transaction>().AsNoTracking().Include(t => t.Category)
            .Where(t => t.Type == FlowType.EXPENSE && t.Date >= monthStart && t.Date <= now)
            .ToListAsync(ct);

        var totalSpent = transactions.Sum(t => t.Amount);

        var spendingByCategory = transactions
            .Where(t => t.Category != null)
            .GroupBy(t => t.Category!.Name)
            .Select(g => new
            {
                category = g.Key,
                amount = g.Sum(t => t.Amount),
                percentage = totalSpent > 0 ? (int)Math.Round((double)(g.Sum(t => t.Amount) / totalSpent * 100)) : 0,
                color = g.First().Category?.Color ?? "#cbd5e1"
            })
            .OrderByDescending(x => x.amount)
            .ToList();

        return new
        {
            totalSpent,
            items = spendingByCategory
        };
    }

    private async Task<object> ComputeNewsAsync(CancellationToken ct)
    {
        var articles = await _newsDb.Articles.AsNoTracking()
            .OrderByDescending(a => a.PublishedAt)
            .Take(4)
            .ToListAsync(ct);

        return articles
            .Select(a => new
            {
                id = a.Id,
                title = a.Title,
                category = a.Category ?? "Market News",
                publishedAt = a.PublishedAt?.ToString("yyyy-MM-dd"),
                date = a.PublishedAt?.ToString("yyyy-MM-dd"),
                excerpt = a.Excerpt,
                summary = a.Excerpt,
                readTimeMinutes = a.ReadTime != null ? (int.TryParse(a.ReadTime.Replace("min", "").Trim(), out var m) ? m : 3) : 3
            })
            .ToList();
    }

    private async Task<object> ComputeInvestmentSummaryAsync(CancellationToken ct)
    {
        var campaigns = await _investmentDb.Campaigns.AsNoTracking().ToListAsync(ct);
        var platforms = await _investmentDb.Platforms.AsNoTracking().ToDictionaryAsync(p => p.Id, p => p.Name, ct);

        var totalSpent = campaigns.Sum(c => c.Spent ?? 0);
        var totalRevenue = campaigns.Sum(c => c.Revenue ?? 0);
        var overallROAS = totalSpent > 0 ? Math.Round((double)(totalRevenue / totalSpent), 2) : 0;

        var topCampaigns = campaigns
            .Select(c =>
            {
                var roas = (c.Spent ?? 0) > 0 ? Math.Round((c.Revenue ?? 0) / c.Spent!.Value, 2) : 0m;
                var platformName = c.PlatformId.HasValue && platforms.TryGetValue(c.PlatformId.Value, out var pn) ? pn : "Platform";
                return new
                {
                    id = c.Id,
                    name = c.Name ?? "Campaign",
                    platformName,
                    roas,
                    status = c.Status ?? "ACTIVE"
                };
            })
            .OrderByDescending(c => c.roas)
            .Take(3)
            .ToList();

        return new
        {
            totalSpent,
            totalRevenue,
            overallROAS,
            topCampaigns
        };
    }

    private async Task<object> ComputePortfolioOverviewAsync(CancellationToken ct)
    {
        var funds = await _mutualFundsDb.MutualFunds.AsNoTracking().ToListAsync(ct);
        var bankProducts = await _bankDb.BankProducts.AsNoTracking().ToListAsync(ct);

        var growthCount = funds.Count(f => f.Category == "GROWTH");
        var balancedCount = funds.Count(f => f.Category == "BALANCED");
        var fixedIncomeCount = funds.Count(f => f.Category == "FIXED_INCOME");

        var topFunds = funds
            .OrderByDescending(f => f.ReturnRate1Y)
            .Take(3)
            .Select(f => new
            {
                id = f.Id,
                name = f.Name,
                amcName = f.AmcName,
                returnRate1Y = f.ReturnRate1Y,
                riskLevel = f.RiskLevel ?? "MODERATE"
            })
            .ToList();

        var fdrs = bankProducts.Where(p => p.Category == "FDR").ToList();
        var bestFDRRate = fdrs.Any() ? fdrs.Max(f => f.InterestRate) : 0;

        return new
        {
            growthCount,
            balancedCount,
            fixedIncomeCount,
            topFunds,
            bestFDRRate,
            hasData = funds.Any() || bankProducts.Any()
        };
    }

    private async Task<object> ComputeUpcomingEventsAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var events = await _calendarDb.CalendarEvents.AsNoTracking()
            .Where(e => e.Date >= today)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Time)
            .Take(5)
            .Select(e => new
            {
                id = e.Id,
                title = e.Title,
                date = e.Date.ToString("yyyy-MM-dd"),
                time = e.Time.HasValue ? e.Time.Value.ToString("HH:mm") : null,
                type = e.Type,
                description = e.Description,
                color = e.Color
            })
            .ToListAsync(ct);

        return events;
    }
}




