using Admin.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Admin.API.Controllers;

[ApiController]
[Authorize(Roles = "admin")]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("dashboard/summary")]
    public async Task<ActionResult<AdminDashboardSummaryDto>> GetDashboardSummary(CancellationToken ct)
    {
        var summary = await _adminService.GetDashboardSummaryAsync(ct);
        return Ok(summary);
    }

    [HttpGet("stats")]
    public async Task<ActionResult<AdminStatsDto>> GetStats(CancellationToken ct)
    {
        var stats = await _adminService.GetStatsAsync(ct);
        return Ok(stats);
    }

    [HttpGet("users")]
    public async Task<ActionResult<List<AdminUserDto>>> GetUsers(CancellationToken ct)
    {
        var users = await _adminService.GetUsersAsync(ct);
        return Ok(users);
    }

    [HttpPut("users/{userId}/status")]
    public async Task<IActionResult> ToggleUserStatus(string userId, [FromBody] ToggleUserStatusRequest request, CancellationToken ct)
    {
        var success = await _adminService.ToggleUserStatusAsync(userId, request.Enabled, ct);
        return success ? Ok(new { success = true }) : BadRequest();
    }

    [HttpPost("users/{userId}/reset-password")]
    public async Task<IActionResult> ResetUserPassword(string userId, [FromBody] ResetUserPasswordRequest request, CancellationToken ct)
    {
        var success = await _adminService.ResetUserPasswordAsync(userId, request.Password, ct);
        return success ? Ok(new { success = true }) : BadRequest();
    }

    [HttpDelete("users/{userId}")]
    public async Task<IActionResult> DeleteUser(string userId, CancellationToken ct)
    {
        var success = await _adminService.DeleteUserAsync(userId, ct);
        return success ? Ok(new { success = true }) : BadRequest();
    }

    [HttpPost("users/bulk-import")]
    public async Task<IActionResult> BulkImportUsers(IFormFile file, CancellationToken ct)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "No file provided" });

        using var stream = file.OpenReadStream();
        var imported = await _adminService.BulkImportUsersAsync(stream, ct);
        return Ok(new { imported });
    }

    [HttpGet("tracker/meta")]
    public async Task<ActionResult<TrackerMetaAdminDto>> GetTrackerMeta(CancellationToken ct)
    {
        var meta = await _adminService.GetTrackerMetaAsync(ct);
        return Ok(meta);
    }

    [HttpPut("tracker/meta")]
    public async Task<IActionResult> UpdateTrackerMeta([FromBody] TrackerMetaAdminDto meta, CancellationToken ct)
    {
        var success = await _adminService.UpdateTrackerMetaAsync(meta, ct);
        return success ? Ok(new { success = true }) : BadRequest();
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<List<AuditLog>>> GetAuditLogs(
        [FromQuery] string? from,
        [FromQuery] string? to,
        [FromQuery] string? userId,
        [FromQuery] string? action,
        CancellationToken ct)
    {
        var logs = await _adminService.GetAuditLogsAsync(from, to, userId, action, ct);
        return Ok(logs);
    }

    [HttpGet("announcements")]
    public async Task<ActionResult<List<Announcement>>> GetAnnouncements(CancellationToken ct)
    {
        var list = await _adminService.GetAnnouncementsAsync(ct);
        return Ok(list);
    }

    [HttpPost("announcements")]
    public async Task<ActionResult<Announcement>> CreateAnnouncement([FromBody] Announcement announcement, CancellationToken ct)
    {
        var created = await _adminService.CreateAnnouncementAsync(announcement, ct);
        return Ok(created);
    }

    [HttpPut("announcements/{id:guid}")]
    public async Task<ActionResult<Announcement>> UpdateAnnouncement(Guid id, [FromBody] Announcement announcement, CancellationToken ct)
    {
        var updated = await _adminService.UpdateAnnouncementAsync(id, announcement, ct);
        return updated != null ? Ok(updated) : NotFound();
    }

    [HttpDelete("announcements/{id:guid}")]
    public async Task<IActionResult> DeleteAnnouncement(Guid id, CancellationToken ct)
    {
        var success = await _adminService.DeleteAnnouncementAsync(id, ct);
        return success ? Ok(new { success = true }) : NotFound();
    }

    [HttpGet("analytics")]
    public async Task<ActionResult<AnalyticsDataDto>> GetAnalytics(CancellationToken ct)
    {
        var data = await _adminService.GetAnalyticsAsync(ct);
        return Ok(data);
    }

    [HttpGet("seed/status")]
    public async Task<ActionResult<SeedStatusDto>> GetSeedStatus(CancellationToken ct)
    {
        var status = await _adminService.GetSeedStatusAsync(ct);
        return Ok(status);
    }

    [HttpPost("seed")]
    public async Task<IActionResult> TriggerSeed([FromBody] TriggerSeedRequest request, CancellationToken ct)
    {
        var success = await _adminService.TriggerSeedAsync(request.Tables, ct);
        return success ? Ok(new { success = true }) : StatusCode(500, new { message = "Seeding failed" });
    }

    // ─────────────────────────────────────────────────────────────
    // Rules / Config Management (P1)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("rules")]
    public async Task<ActionResult<List<RuleConfigDto>>> GetRules([FromQuery] string? category, CancellationToken ct)
    {
        var rules = await _adminService.GetRulesAsync(category, ct);
        return Ok(rules);
    }

    [HttpGet("rules/{ruleKey}")]
    public async Task<ActionResult<RuleConfigDto>> GetRuleByKey(string ruleKey, CancellationToken ct)
    {
        var rule = await _adminService.GetRuleByKeyAsync(ruleKey, ct);
        return rule != null ? Ok(rule) : NotFound();
    }

    [HttpPost("rules")]
    public async Task<ActionResult<RuleConfigDto>> SaveRule([FromBody] SaveRuleConfigRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "Admin";
        var saved = await _adminService.SaveRuleAsync(request, username, ct);
        return Ok(saved);
    }

    [HttpDelete("rules/{id:guid}")]
    public async Task<IActionResult> DeleteRule(Guid id, CancellationToken ct)
    {
        var success = await _adminService.DeleteRuleAsync(id, ct);
        return success ? Ok(new { success = true }) : NotFound();
    }

    // ─────────────────────────────────────────────────────────────
    // Data Freshness Tracker (P1)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("freshness")]
    public async Task<ActionResult<FreshnessOverviewDto>> GetFreshness(CancellationToken ct)
    {
        var freshness = await _adminService.GetFreshnessOverviewAsync(ct);
        return Ok(freshness);
    }

    [HttpPost("freshness/{category}/{entityId}/touch")]
    public async Task<IActionResult> TouchFreshness(string category, string entityId, [FromBody] TouchFreshnessRequest? body, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "Admin";
        var success = await _adminService.TouchFreshnessAsync(category, entityId, username, body?.Notes, ct);
        return success ? Ok(new { success = true }) : BadRequest();
    }

    // ─────────────────────────────────────────────────────────────
    // Scam Shield Review Queue (P1)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("scam-shield/queue")]
    public async Task<ActionResult<List<ScamShieldReviewDto>>> GetScamReviewQueue([FromQuery] string? status, CancellationToken ct)
    {
        var queue = await _adminService.GetScamReviewQueueAsync(status, ct);
        return Ok(queue);
    }

    [HttpPut("scam-shield/{id:guid}/review")]
    public async Task<ActionResult<ScamShieldReviewDto>> UpdateScamReview(Guid id, [FromBody] UpdateScamReviewRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "Admin";
        var updated = await _adminService.UpdateScamReviewAsync(id, request, username, ct);
        return updated != null ? Ok(updated) : NotFound();
    }

    // ─────────────────────────────────────────────────────────────
    // Sessions & RBAC (P1.4)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("sessions")]
    public async Task<ActionResult<List<AdminSessionDto>>> GetSessions(CancellationToken ct)
    {
        var sessions = await _adminService.GetSessionsAsync(ct);
        return Ok(sessions);
    }

    [HttpPost("sessions/{id:guid}/revoke")]
    public async Task<IActionResult> RevokeSession(Guid id, CancellationToken ct)
    {
        var success = await _adminService.RevokeSessionAsync(id, ct);
        return success ? Ok(new { success = true, message = "Session revoked." }) : NotFound();
    }

    [HttpGet("roles")]
    public async Task<ActionResult<List<AdminRoleDto>>> GetRoles(CancellationToken ct)
    {
        var roles = await _adminService.GetRolesAsync(ct);
        return Ok(roles);
    }

    [HttpPost("roles")]
    public async Task<ActionResult<AdminRoleDto>> SaveRole([FromBody] SaveAdminRoleRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "SuperAdmin";
        var role = await _adminService.SaveRoleAsync(request, username, ct);
        return Ok(role);
    }

    // ─────────────────────────────────────────────────────────────
    // AI Governance & LLM Management (P2.1)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("ai/prompts")]
    public async Task<ActionResult<List<AiPromptDto>>> GetAiPrompts(CancellationToken ct)
    {
        var prompts = await _adminService.GetAiPromptsAsync(ct);
        return Ok(prompts);
    }

    [HttpPost("ai/prompts")]
    public async Task<ActionResult<AiPromptDto>> SaveAiPrompt([FromBody] SaveAiPromptRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "Admin";
        var prompt = await _adminService.SaveAiPromptAsync(request, username, ct);
        return Ok(prompt);
    }

    [HttpGet("ai/feedback")]
    public async Task<ActionResult<List<AiFeedbackDto>>> GetAiFeedback([FromQuery] string? status, CancellationToken ct)
    {
        var feedback = await _adminService.GetAiFeedbackAsync(status, ct);
        return Ok(feedback);
    }

    [HttpPost("ai/feedback/{id:guid}/resolve")]
    public async Task<IActionResult> ResolveAiFeedback(Guid id, [FromBody] ResolveAiFeedbackRequest request, CancellationToken ct)
    {
        var ok = await _adminService.ResolveAiFeedbackAsync(id, request, ct);
        return ok ? Ok(new { success = true }) : NotFound();
    }

    // ─────────────────────────────────────────────────────────────
    // User Reports & Support Tickets (P2.2)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("tickets")]
    public async Task<ActionResult<List<SupportTicketDto>>> GetTickets([FromQuery] string? status, CancellationToken ct)
    {
        var tickets = await _adminService.GetTicketsAsync(status, ct);
        return Ok(tickets);
    }

    [HttpPut("tickets/{id:guid}")]
    public async Task<ActionResult<SupportTicketDto>> UpdateTicket(Guid id, [FromBody] UpdateTicketStatusRequest request, CancellationToken ct)
    {
        var updated = await _adminService.UpdateTicketAsync(id, request, ct);
        return updated != null ? Ok(updated) : NotFound();
    }

    // ─────────────────────────────────────────────────────────────
    // Feature Flags & Security Alerts (P2.3)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("feature-flags")]
    public async Task<ActionResult<List<FeatureFlagDto>>> GetFeatureFlags(CancellationToken ct)
    {
        var flags = await _adminService.GetFeatureFlagsAsync(ct);
        return Ok(flags);
    }

    [HttpPost("feature-flags")]
    public async Task<ActionResult<FeatureFlagDto>> SaveFeatureFlag([FromBody] SaveFeatureFlagRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "Admin";
        var flag = await _adminService.SaveFeatureFlagAsync(request, username, ct);
        return Ok(flag);
    }

    [HttpGet("security/alerts")]
    public async Task<ActionResult<List<SecurityAlertDto>>> GetSecurityAlerts(CancellationToken ct)
    {
        var alerts = await _adminService.GetSecurityAlertsAsync(ct);
        return Ok(alerts);
    }

    [HttpPost("security/alerts/{id:guid}/acknowledge")]
    public async Task<IActionResult> AcknowledgeSecurityAlert(Guid id, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "Admin";
        var ok = await _adminService.AcknowledgeSecurityAlertAsync(id, username, ct);
        return ok ? Ok(new { success = true }) : NotFound();
    }

    // ─────────────────────────────────────────────────────────────
    // Learning Curriculum (P2.4)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("learning/curriculum")]
    public async Task<ActionResult<List<LearningCurriculumDto>>> GetCurriculum(CancellationToken ct)
    {
        var items = await _adminService.GetCurriculumAsync(ct);
        return Ok(items);
    }

    [HttpPost("learning/curriculum")]
    public async Task<ActionResult<LearningCurriculumDto>> SaveCurriculum([FromBody] SaveCurriculumItemRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "CurriculumLead";
        var item = await _adminService.SaveCurriculumItemAsync(request, username, ct);
        return Ok(item);
    }

    // ─────────────────────────────────────────────────────────────
    // Privacy & DSAR (P2.5)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("privacy/requests")]
    public async Task<ActionResult<List<PrivacyDsarDto>>> GetDsarRequests(CancellationToken ct)
    {
        var list = await _adminService.GetDsarRequestsAsync(ct);
        return Ok(list);
    }

    [HttpPut("privacy/requests/{id:guid}")]
    public async Task<IActionResult> UpdateDsarStatus(Guid id, [FromBody] UpdateDsarStatusRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "PrivacyAdmin";
        var ok = await _adminService.UpdateDsarStatusAsync(id, request, username, ct);
        return ok ? Ok(new { success = true }) : NotFound();
    }

    // ─────────────────────────────────────────────────────────────
    // Forex & Exchange Rates (P3)
    // ─────────────────────────────────────────────────────────────
    [HttpGet("forex/rates")]
    public async Task<ActionResult<List<ForexRateDto>>> GetForexRates(CancellationToken ct)
    {
        var rates = await _adminService.GetForexRatesAsync(ct);
        return Ok(rates);
    }

    [HttpPost("forex/rates")]
    public async Task<ActionResult<ForexRateDto>> SaveForexOverride([FromBody] SaveForexOverrideRequest request, CancellationToken ct)
    {
        var username = User.Identity?.Name ?? "TreasuryAdmin";
        var rate = await _adminService.SaveForexOverrideAsync(request, username, ct);
        return Ok(rate);
    }
}

public sealed class TouchFreshnessRequest
{
    public string? Notes { get; set; }
}

