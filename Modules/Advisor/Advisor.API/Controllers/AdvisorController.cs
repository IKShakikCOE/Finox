using Advisor.Application;
using Advisor.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Advisor.API.Controllers;

[ApiController]
[Route("api/advisor")]
public sealed class AdvisorController : ControllerBase
{
    private readonly IAdvisorService _advisor;

    public AdvisorController(IAdvisorService advisor) => _advisor = advisor;

    [HttpPost("chat")]
    public async Task<ActionResult<AdvisorMessageDto>> Chat([FromBody] AdvisorChatRequest request, CancellationToken ct)
        => Ok(await _advisor.ReplyAsync(request, ct));

    [HttpGet("conversations")]
    public async Task<ActionResult<IReadOnlyList<AdvisorConversationDto>>> GetConversations(CancellationToken ct)
        => Ok(await _advisor.GetConversationsAsync(ct));

    [HttpGet("history")]
    public async Task<ActionResult<IReadOnlyList<AdvisorMessageDto>>> History([FromQuery] Guid? conversationId, CancellationToken ct)
        => Ok(await _advisor.GetHistoryAsync(conversationId, ct));

    [HttpDelete("history")]
    public async Task<IActionResult> ClearHistory([FromQuery] Guid? conversationId, CancellationToken ct)
    {
        await _advisor.ClearHistoryAsync(conversationId, ct);
        return NoContent();
    }
}
