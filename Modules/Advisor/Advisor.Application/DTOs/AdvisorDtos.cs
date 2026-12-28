using System.ComponentModel.DataAnnotations;

namespace Advisor.Application.DTOs;

public sealed class AdvisorChatRequest
{
    [Required, MaxLength(4000)]
    public string Message { get; set; } = string.Empty;

    public string? Context { get; set; }
    public Guid? ConversationId { get; set; }
}

public sealed record AdvisorMessageDto(
    Guid Id,
    Guid? ConversationId,
    string Role,
    string Content,
    DateTimeOffset SentAt);

public sealed record AdvisorConversationDto(
    Guid Id,
    string Title,
    DateTimeOffset LastMessageAt,
    bool IsArchived,
    DateTime CreatedAt);
