namespace Dashboard.Domain.Entities;

public sealed class Account
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public string Currency { get; set; } = "BDT";
    public bool IsActive { get; set; }
}

public sealed class Category
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public string? Color { get; set; }
    public Guid? ParentId { get; set; }
}

public sealed class LedgerTransaction
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal BdtEquivalent { get; set; }
    public string Type { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public Guid? CategoryId { get; set; }
    public Category? Category { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public sealed class Budget
{
    public Guid Id { get; set; }
    public Guid OwnerId { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public decimal AllocatedAmount { get; set; }
    public string Period { get; set; } = "MONTHLY";
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public int? AlertThreshold { get; set; }
    public bool IsActive { get; set; }
}

public sealed class Article
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Category { get; set; }
    public DateOnly? PublishedAt { get; set; }
    public string? Excerpt { get; set; }
    public string? ReadTime { get; set; }
}

public sealed class AdPlatform
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public sealed class AdCampaign
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }
    public Guid? PlatformId { get; set; }
    public string? Name { get; set; }
    public string? Status { get; set; }
    public decimal? Spent { get; set; }
    public decimal? Revenue { get; set; }
}

public sealed class MutualFund
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string AmcName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal ReturnRate1Y { get; set; }
    public string? RiskLevel { get; set; }
}

public sealed class BankProduct
{
    public Guid Id { get; set; }
    public string Category { get; set; } = string.Empty;
    public decimal InterestRate { get; set; }
}

public sealed class CalendarEvent
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public TimeOnly? Time { get; set; }
    public string Type { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Color { get; set; }
}
