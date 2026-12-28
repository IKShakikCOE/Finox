using Finox.Shared.Domain;

namespace News.Domain;

public sealed class Article : IEntity
{
    public Guid Id { get; set; }
    public string? Category { get; set; } // News | Tips | Advice | Books | Learning
    public string Title { get; set; } = string.Empty;
    public string? Excerpt { get; set; }
    public string? Content { get; set; }
    public string? Author { get; set; }
    public DateOnly? PublishedAt { get; set; }
    public string? ReadTime { get; set; }
    public List<string> Tags { get; set; } = new();
    public string? Image { get; set; }
    public bool Featured { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}
