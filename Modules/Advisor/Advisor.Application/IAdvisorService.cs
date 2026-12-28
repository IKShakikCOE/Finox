using Advisor.Application.DTOs;

namespace Advisor.Application;

public interface IAdvisorService
{
    Task<AdvisorMessageDto> ReplyAsync(AdvisorChatRequest request, CancellationToken ct = default);
    Task<IReadOnlyList<AdvisorMessageDto>> GetHistoryAsync(Guid? conversationId, CancellationToken ct = default);
    Task<IReadOnlyList<AdvisorConversationDto>> GetConversationsAsync(CancellationToken ct = default);
    Task ClearHistoryAsync(Guid? conversationId, CancellationToken ct = default);
}
