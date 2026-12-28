using Dashboard.Application.DTOs;
using Dashboard.Application.Interfaces;
using Dashboard.Domain.ReadModels;
using Dashboard.Infrastructure.Persistence;
using Finox.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.Infrastructure.Services;

/// <summary>
/// Read-only Dashboard aggregation service performing SQL-side SUM/GROUP BY/ORDER BY
/// projections via <see cref="DashboardReadDbContext"/> without loading unbounded tables into RAM.
/// </summary>
public sealed class DashboardService : IDashboardService
{
    private readonly DashboardReadDbContext _db;

    public DashboardService(DashboardReadDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);
        var lastMonthEnd = monthStart.AddDays(-1);

        var accountCount = await _db.Accounts.CountAsync(ct);
        decimal totalBalance;
        if (accountCount > 0)
        {
            totalBalance = await _db.Accounts.SumAsync(a => a.Balance, ct);
        }
        else
        {
            var totals = await _db.Transactions
                .GroupBy(t => t.Type)
                .Select(g => new { Type = g.Key, Total = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount) })
                .ToListAsync(ct);

            var allIncome = totals.FirstOrDefault(x => x.Type == "INCOME")?.Total ?? 0m;
            var allExpense = totals.FirstOrDefault(x => x.Type == "EXPENSE")?.Total ?? 0m;
            totalBalance = allIncome - allExpense;
        }

        var periodTotals = await _db.Transactions
            .Where(t => t.Date >= lastMonthStart && t.Date <= now)
            .GroupBy(t => new { t.Type, IsCurrent = t.Date >= monthStart })
            .Select(g => new
            {
                g.Key.Type,
                g.Key.IsCurrent,
                Total = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
            })
            .ToListAsync(ct);

        var monthlyIncome = periodTotals.FirstOrDefault(x => x.IsCurrent && x.Type == "INCOME")?.Total ?? 0m;
        var monthlyExpense = periodTotals.FirstOrDefault(x => x.IsCurrent && x.Type == "EXPENSE")?.Total ?? 0m;
        var lastMonthExpense = periodTotals.FirstOrDefault(x => !x.IsCurrent && x.Type == "EXPENSE")?.Total ?? 0m;

        var netSavings = monthlyIncome - monthlyExpense;
        var savingsRate = MoneyHelper.SafePercentageInt(netSavings, monthlyIncome);
        var expenseChangePercent = lastMonthExpense > 0
            ? MoneyHelper.SafePercentageDouble(monthlyExpense - lastMonthExpense, lastMonthExpense)
            : 0d;
        var balanceChangePercent = totalBalance != 0
            ? MoneyHelper.SafePercentageDouble(netSavings, Math.Abs(totalBalance))
            : 0d;

        return new DashboardSummaryDto(
            totalBalance,
            monthlyIncome,
            monthlyExpense,
            netSavings,
            savingsRate,
            balanceChangePercent,
            expenseChangePercent);
    }

    public async Task<IReadOnlyList<AssetAllocationDto>> GetAllocationsAsync(CancellationToken ct)
    {
        var accounts = await _db.Accounts
            .Select(a => new { a.Name, a.Type, a.Balance })
            .ToListAsync(ct);

        var totalPositive = accounts.Where(a => a.Balance > 0).Sum(a => a.Balance);
        if (totalPositive == 0)
        {
            var total = accounts.Sum(a => a.Balance);
            totalPositive = total > 0 ? total : 1m;
        }

        return accounts
            .Select(a =>
            {
                var (color, textColor) = a.Type switch
                {
                    "BANK" => ("bg-blue-500", "text-blue-500"),
                    "MOBILE_BANKING" => ("bg-emerald-500", "text-emerald-500"),
                    "CASH" => ("bg-amber-500", "text-amber-500"),
                    "CREDIT_CARD" => ("bg-purple-500", "text-purple-500"),
                    _ => ("bg-indigo-500", "text-indigo-500")
                };

                var label = FormatAccountType(a.Type);
                var pct = Math.Max(0, MoneyHelper.SafePercentageInt(a.Balance, totalPositive));
                return new AssetAllocationDto(
                    a.Name,
                    $"{label} - ৳ {a.Balance:N0}",
                    pct,
                    color,
                    textColor);
            })
            .OrderByDescending(x => x.Percentage)
            .ToList();
    }

    public async Task<IReadOnlyList<RecentTransactionDto>> GetRecentTransactionsAsync(CancellationToken ct)
    {
        var rows = await _db.Transactions
            .OrderByDescending(t => t.Date)
            .Take(10)
            .Select(t => new
            {
                t.Title,
                CategoryName = t.Category != null ? t.Category.Name : null,
                CategoryIcon = t.Category != null ? t.Category.Icon : null,
                CategoryColor = t.Category != null ? t.Category.Color : null,
                Amount = t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount,
                t.Type,
                t.Date
            })
            .ToListAsync(ct);

        return rows
            .Select((t, i) => new RecentTransactionDto(
                i + 1,
                t.Title,
                t.Title,
                t.CategoryName != null
                    ? new TransactionCategoryBadgeDto(t.CategoryName, t.CategoryIcon, t.CategoryColor)
                    : null,
                t.Amount,
                t.Type.ToUpperInvariant(),
                t.Date.ToString("yyyy-MM-dd")))
            .ToList();
    }

    public async Task<IReadOnlyList<DashboardNotificationDto>> GetNotificationsAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);
        var lastMonthStart = monthStart.AddMonths(-1);
        var lastMonthEnd = monthStart.AddDays(-1);

        var periodTotals = await _db.Transactions
            .Where(t => t.Date >= lastMonthStart && t.Date <= now)
            .GroupBy(t => new { t.Type, IsCurrent = t.Date >= monthStart })
            .Select(g => new
            {
                g.Key.Type,
                g.Key.IsCurrent,
                Total = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
            })
            .ToListAsync(ct);

        var budgets = await _db.Budgets
            .Where(b => b.IsActive && b.AllocatedAmount > 0)
            .Select(b => new
            {
                b.CategoryId,
                CategoryName = b.Category != null ? b.Category.Name : "Category",
                b.AllocatedAmount,
                b.AlertThreshold
            })
            .ToListAsync(ct);

        var spentByCategory = await _db.Transactions
            .Where(t => t.Type == "EXPENSE" && t.CategoryId != null && t.Date >= monthStart && t.Date <= now)
            .GroupBy(t => t.CategoryId!.Value)
            .Select(g => new
            {
                CategoryId = g.Key,
                Spent = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
            })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Spent, ct);

        var notifications = new List<DashboardNotificationDto>();
        var nextId = 1;

        foreach (var b in budgets)
        {
            var spent = spentByCategory.GetValueOrDefault(b.CategoryId, 0m);
            var pct = MoneyHelper.SafePercentageInt(spent, b.AllocatedAmount);

            if (spent > b.AllocatedAmount)
            {
                notifications.Add(new DashboardNotificationDto(
                    nextId++,
                    "budget",
                    "Budget Exceeded",
                    $"You have exceeded your {b.CategoryName} budget by ৳ {spent - b.AllocatedAmount:N0}.",
                    "TODAY",
                    "pi pi-exclamation-triangle",
                    "bg-red-100 dark:bg-red-400/10",
                    "text-red-500"));
            }
            else if (pct >= (b.AlertThreshold ?? 80))
            {
                notifications.Add(new DashboardNotificationDto(
                    nextId++,
                    "budget",
                    "Near Budget Limit",
                    $"{b.CategoryName} budget is at {pct}% capacity.",
                    "TODAY",
                    "pi pi-info-circle",
                    "bg-yellow-100 dark:bg-yellow-400/10",
                    "text-yellow-500"));
            }
        }

        var monthlyIncome = periodTotals.FirstOrDefault(x => x.IsCurrent && x.Type == "INCOME")?.Total ?? 0m;
        var monthlyExpense = periodTotals.FirstOrDefault(x => x.IsCurrent && x.Type == "EXPENSE")?.Total ?? 0m;
        var lastMonthIncome = periodTotals.FirstOrDefault(x => !x.IsCurrent && x.Type == "INCOME")?.Total ?? 0m;
        var lastMonthExpense = periodTotals.FirstOrDefault(x => !x.IsCurrent && x.Type == "EXPENSE")?.Total ?? 0m;

        var savingsRate = MoneyHelper.SafePercentageInt(monthlyIncome - monthlyExpense, monthlyIncome);
        var lastMonthSavingsRate = MoneyHelper.SafePercentageInt(lastMonthIncome - lastMonthExpense, lastMonthIncome);

        if (savingsRate > lastMonthSavingsRate && monthlyIncome > 0)
        {
            notifications.Add(new DashboardNotificationDto(
                nextId,
                "analytics",
                "Savings Insight",
                $"Your net savings rate ({savingsRate}%) increased compared to last month ({lastMonthSavingsRate}%).",
                "LAST WEEK",
                "pi pi-arrow-up",
                "bg-green-100 dark:bg-green-400/10",
                "text-green-500"));
        }

        return notifications;
    }

    public async Task<IReadOnlyList<CashFlowPointDto>> GetCashFlowAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var rangeStart = new DateOnly(now.Year, now.Month, 1).AddMonths(-5);
        var rangeEnd = new DateOnly(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));

        var grouped = await _db.Transactions
            .Where(t => t.Date >= rangeStart && t.Date <= rangeEnd && (t.Type == "INCOME" || t.Type == "EXPENSE"))
            .GroupBy(t => new { t.Date.Year, t.Date.Month, t.Type })
            .Select(g => new
            {
                g.Key.Year,
                g.Key.Month,
                g.Key.Type,
                Total = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
            })
            .ToListAsync(ct);

        return Enumerable.Range(0, 6).Select(i =>
        {
            var m = rangeStart.AddMonths(i);
            var income = grouped.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month && x.Type == "INCOME")?.Total ?? 0m;
            var expense = grouped.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month && x.Type == "EXPENSE")?.Total ?? 0m;
            return new CashFlowPointDto(m.ToString("MMM"), income, expense, income - expense);
        }).ToList();
    }

    public async Task<IReadOnlyList<BudgetHealthGroupDto>> GetBudgetHealthAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);

        var budgets = await _db.Budgets
            .Where(b => b.IsActive)
            .Select(b => new
            {
                b.Id,
                b.CategoryId,
                b.AllocatedAmount,
                b.Period,
                b.StartDate,
                b.EndDate,
                b.AlertThreshold
            })
            .ToListAsync(ct);

        if (budgets.Count == 0)
            return [];

        var categories = await _db.Categories
            .Select(c => new CategoryReadModel
            {
                Id = c.Id,
                Name = c.Name,
                Icon = c.Icon,
                Color = c.Color,
                ParentId = c.ParentId
            })
            .ToDictionaryAsync(c => c.Id, ct);

        var minDate = budgets.Min(b => ResolvePeriodStart(b.Period, b.StartDate, now, monthStart));
        var maxDate = budgets.Max(b => b.EndDate ?? now);

        var expenseRows = await _db.Transactions
            .Where(t => t.Type == "EXPENSE" && t.CategoryId != null && t.Date >= minDate && t.Date <= maxDate)
            .GroupBy(t => new { CategoryId = t.CategoryId!.Value, t.Date })
            .Select(g => new
            {
                g.Key.CategoryId,
                g.Key.Date,
                Total = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
            })
            .ToListAsync(ct);

        var items = budgets.Select(b =>
        {
            categories.TryGetValue(b.CategoryId, out var cat);
            var scopeIds = new HashSet<Guid> { b.CategoryId };
            foreach (var child in categories.Values.Where(c => c.ParentId == b.CategoryId))
                scopeIds.Add(child.Id);

            var start = ResolvePeriodStart(b.Period, b.StartDate, now, monthStart);
            var end = b.EndDate ?? now;

            var spent = expenseRows
                .Where(r => scopeIds.Contains(r.CategoryId) && r.Date >= start && r.Date <= end)
                .Sum(r => r.Total);

            var pct = MoneyHelper.SafePercentageInt(spent, b.AllocatedAmount);
            var isOver = spent > b.AllocatedAmount;
            var isNear = !isOver && pct >= (b.AlertThreshold ?? 80);

            return new BudgetHealthItemDto(
                b.Id,
                b.CategoryId,
                cat != null ? new BudgetCategoryRefDto(cat.Id, cat.Name, cat.Icon, cat.Color, cat.ParentId) : null,
                b.AllocatedAmount,
                b.AllocatedAmount,
                spent,
                spent,
                b.AllocatedAmount - spent,
                pct,
                isOver,
                isNear,
                b.Period);
        }).ToList();

        return items
            .Where(x => x.Category != null)
            .GroupBy(x =>
            {
                var parentId = x.Category!.ParentId;
                if (parentId.HasValue && categories.TryGetValue(parentId.Value, out var parent))
                    return parent;
                return categories.TryGetValue(x.CategoryId, out var self)
                    ? self
                    : new CategoryReadModel { Id = x.CategoryId, Name = "Other" };
            })
            .Select(g =>
            {
                var subBudgets = g.ToList();
                var totalAllocated = subBudgets.Sum(s => s.AllocatedAmount);
                var totalSpent = subBudgets.Sum(s => s.Spent);
                var pct = MoneyHelper.SafePercentageInt(totalSpent, totalAllocated);
                var isOver = totalSpent > totalAllocated;
                var isNear = !isOver && pct >= 80;

                return new BudgetHealthGroupDto(
                    new ParentCategoryRefDto(g.Key.Id, g.Key.Name, g.Key.Icon),
                    subBudgets,
                    totalAllocated,
                    totalSpent,
                    pct,
                    totalAllocated - totalSpent,
                    isOver,
                    isNear);
            })
            .ToList();
    }

    public async Task<SpendingByCategoryDto> GetSpendingByCategoryAsync(CancellationToken ct)
    {
        var now = DateOnly.FromDateTime(DateTime.UtcNow);
        var monthStart = new DateOnly(now.Year, now.Month, 1);

        var grouped = await _db.Transactions
            .Where(t => t.Type == "EXPENSE" && t.Category != null && t.Date >= monthStart && t.Date <= now)
            .GroupBy(t => new { t.Category!.Name, t.Category.Color })
            .Select(g => new
            {
                g.Key.Name,
                Color = g.Key.Color ?? "#cbd5e1",
                Amount = g.Sum(t => t.BdtEquivalent > 0 ? t.BdtEquivalent : t.Amount)
            })
            .OrderByDescending(x => x.Amount)
            .ToListAsync(ct);

        var totalSpent = grouped.Sum(x => x.Amount);
        var items = grouped
            .Select(x => new CategorySpendingItemDto(
                x.Name,
                x.Amount,
                MoneyHelper.SafePercentageInt(x.Amount, totalSpent),
                x.Color))
            .ToList();

        return new SpendingByCategoryDto(totalSpent, items);
    }

    public async Task<IReadOnlyList<FinancialNewsItemDto>> GetFinancialNewsAsync(CancellationToken ct)
    {
        var rows = await _db.Articles
            .OrderByDescending(a => a.PublishedAt)
            .Take(4)
            .Select(a => new
            {
                a.Id,
                a.Title,
                Category = a.Category ?? "Market News",
                a.PublishedAt,
                a.Excerpt,
                a.ReadTime
            })
            .ToListAsync(ct);

        return rows.Select(a =>
        {
            var dateStr = a.PublishedAt?.ToString("yyyy-MM-dd");
            var readMins = a.ReadTime != null && int.TryParse(a.ReadTime.Replace("min", "").Replace("read", "").Trim(), out var m) ? m : 3;
            return new FinancialNewsItemDto(a.Id, a.Title, a.Category, dateStr, dateStr, a.Excerpt, a.Excerpt, readMins);
        }).ToList();
    }

    public async Task<InvestmentPerformanceDto> GetInvestmentPerformanceAsync(CancellationToken ct)
    {
        var totals = await _db.AdCampaigns
            .GroupBy(_ => 1)
            .Select(g => new
            {
                TotalSpent = g.Sum(c => c.Spent ?? 0m),
                TotalRevenue = g.Sum(c => c.Revenue ?? 0m)
            })
            .FirstOrDefaultAsync(ct);

        var totalSpent = totals?.TotalSpent ?? 0m;
        var totalRevenue = totals?.TotalRevenue ?? 0m;
        var overallRoas = totalSpent > 0
            ? Math.Round((double)(totalRevenue / totalSpent), 2, MidpointRounding.AwayFromZero)
            : 0d;

        var platforms = await _db.AdPlatforms.ToDictionaryAsync(p => p.Id, p => p.Name, ct);
        var topCampaigns = await _db.AdCampaigns
            .OrderByDescending(c => c.Spent > 0 ? (c.Revenue ?? 0m) / c.Spent!.Value : 0m)
            .Take(3)
            .Select(c => new
            {
                c.Id,
                Name = c.Name ?? "Campaign",
                c.PlatformId,
                Spent = c.Spent ?? 0m,
                Revenue = c.Revenue ?? 0m,
                Status = c.Status ?? "ACTIVE"
            })
            .ToListAsync(ct);

        var topDtos = topCampaigns.Select(c =>
        {
            var roas = c.Spent > 0 ? Math.Round(c.Revenue / c.Spent, 2, MidpointRounding.AwayFromZero) : 0m;
            var platformName = c.PlatformId.HasValue && platforms.TryGetValue(c.PlatformId.Value, out var pn) ? pn : "Platform";
            return new TopCampaignDto(c.Id, c.Name, platformName, roas, c.Status);
        }).ToList();

        return new InvestmentPerformanceDto(totalSpent, totalRevenue, overallRoas, topDtos);
    }

    public async Task<PortfolioOverviewDto> GetPortfolioOverviewAsync(CancellationToken ct)
    {
        var fundCounts = await _db.MutualFunds
            .GroupBy(f => f.Category)
            .Select(g => new { Category = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var topFunds = await _db.MutualFunds
            .OrderByDescending(f => f.ReturnRate1Y)
            .Take(3)
            .Select(f => new TopFundDto(
                f.Id,
                f.Name,
                f.AmcName,
                f.ReturnRate1Y,
                f.RiskLevel ?? "MODERATE"))
            .ToListAsync(ct);

        var bestFdrRate = await _db.BankProducts
            .Where(p => p.Category == "FDR")
            .MaxAsync(p => (decimal?)p.InterestRate, ct) ?? 0m;

        var growthCount = fundCounts.FirstOrDefault(x => x.Category == "GROWTH")?.Count ?? 0;
        var balancedCount = fundCounts.FirstOrDefault(x => x.Category == "BALANCED")?.Count ?? 0;
        var fixedIncomeCount = fundCounts.FirstOrDefault(x => x.Category == "FIXED_INCOME")?.Count ?? 0;
        var hasData = fundCounts.Count > 0 || await _db.BankProducts.AnyAsync(ct);

        return new PortfolioOverviewDto(growthCount, balancedCount, fixedIncomeCount, topFunds, bestFdrRate, hasData);
    }

    public async Task<IReadOnlyList<UpcomingEventDto>> GetUpcomingEventsAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var rows = await _db.CalendarEvents
            .Where(e => e.Date >= today)
            .OrderBy(e => e.Date)
            .ThenBy(e => e.Time)
            .Take(5)
            .ToListAsync(ct);

        return rows
            .Select(e => new UpcomingEventDto(
                e.Id,
                e.Title,
                e.Date.ToString("yyyy-MM-dd"),
                e.Time?.ToString("HH:mm"),
                e.Type,
                e.Description,
                e.Color))
            .ToList();
    }

    private static DateOnly ResolvePeriodStart(string period, DateOnly? startDate, DateOnly now, DateOnly monthStart) =>
        startDate ?? period switch
        {
            "WEEKLY" => now.AddDays(-(((int)now.DayOfWeek + 1) % 7)),
            "YEARLY" => new DateOnly(now.Year, 1, 1),
            _ => monthStart
        };

    private static string FormatAccountType(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "Account";
        var spaced = raw.Replace('_', ' ').ToLowerInvariant();
        return char.ToUpperInvariant(spaced[0]) + spaced[1..];
    }
}
