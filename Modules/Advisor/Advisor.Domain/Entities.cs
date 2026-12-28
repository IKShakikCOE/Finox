using Finox.Shared.Domain;

namespace Advisor.Domain;

public sealed class AdvisorConversation : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }
    public string Title { get; set; } = "New Conversation";
    public DateTimeOffset LastMessageAt { get; set; } = DateTimeOffset.UtcNow;
    public bool IsArchived { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public sealed class AdvisorMessage : IOwnedEntity
{
    public Guid Id { get; set; }
    public Guid? OwnerId { get; set; }
    public Guid? ConversationId { get; set; }
    public string Role { get; set; } = string.Empty; // user | assistant | system
    public string Content { get; set; } = string.Empty; // Markdown
    public DateTimeOffset SentAt { get; set; } = DateTimeOffset.UtcNow;
}
