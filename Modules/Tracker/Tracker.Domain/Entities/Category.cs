using Finox.Shared.Domain;

namespace Tracker.Domain;

/// <summary>Transaction category mapped to <c>tracker.categories</c>.</summary>
public sealed class Category : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Code { get; set; }
    public FlowType Type { get; set; }
    public string? Icon { get; set; }
    public string? Color { get; set; }

    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }

    public int SortOrder { get; set; }
    public bool IsSystem { get; set; }
    public bool IsFixed { get; set; }
    public bool IsActive { get; set; } = true;

    public ICollection<Category> Children { get; set; } = new List<Category>();
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Budget> Budgets { get; set; } = new List<Budget>();

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
