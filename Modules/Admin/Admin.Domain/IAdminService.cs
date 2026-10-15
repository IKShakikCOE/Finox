namespace Admin.Domain;

public interface IAdminService
{
    Task<AdminDashboardSummaryDto> GetDashboardSummaryAsync(CancellationToken ct = default);
    Task<AdminStatsDto> GetStatsAsync(CancellationToken ct = default);
    Task<List<AdminUserDto>> GetUsersAsync(CancellationToken ct = default);
    Task<bool> ToggleUserStatusAsync(string userId, bool enabled, CancellationToken ct = default);
    Task<bool> ResetUserPasswordAsync(string userId, string newPassword, CancellationToken ct = default);
    Task<bool> DeleteUserAsync(string userId, CancellationToken ct = default);
    Task<int> BulkImportUsersAsync(Stream csvOrJsonStream, CancellationToken ct = default);
    Task<TrackerMetaAdminDto> GetTrackerMetaAsync(CancellationToken ct = default);
    Task<bool> UpdateTrackerMetaAsync(TrackerMetaAdminDto meta, CancellationToken ct = default);
    Task<List<AuditLog>> GetAuditLogsAsync(string? from, string? to, string? userId, string? action, CancellationToken ct = default);
    Task<List<Announcement>> GetAnnouncementsAsync(CancellationToken ct = default);
    Task<Announcement> CreateAnnouncementAsync(Announcement announcement, CancellationToken ct = default);
    Task<Announcement?> UpdateAnnouncementAsync(Guid id, Announcement announcement, CancellationToken ct = default);
    Task<bool> DeleteAnnouncementAsync(Guid id, CancellationToken ct = default);
    Task<AnalyticsDataDto> GetAnalyticsAsync(CancellationToken ct = default);
    Task<SeedStatusDto> GetSeedStatusAsync(CancellationToken ct = default);
    Task<bool> TriggerSeedAsync(List<string>? tables, CancellationToken ct = default);

    // Rules / Config Management (P1)
    Task<List<RuleConfigDto>> GetRulesAsync(string? category = null, CancellationToken ct = default);
    Task<RuleConfigDto?> GetRuleByKeyAsync(string ruleKey, CancellationToken ct = default);
    Task<RuleConfigDto> SaveRuleAsync(SaveRuleConfigRequest request, string? modifiedBy, CancellationToken ct = default);
    Task<bool> DeleteRuleAsync(Guid id, CancellationToken ct = default);

    // Data Freshness Tracker (P1)
    Task<FreshnessOverviewDto> GetFreshnessOverviewAsync(CancellationToken ct = default);
    Task<bool> TouchFreshnessAsync(string category, string entityId, string verifiedBy, string? notes, CancellationToken ct = default);

    // Scam Shield Review Queue (P1)
    Task<List<ScamShieldReviewDto>> GetScamReviewQueueAsync(string? status = null, CancellationToken ct = default);
    Task<ScamShieldReviewDto?> UpdateScamReviewAsync(Guid id, UpdateScamReviewRequest request, string? reviewedBy, CancellationToken ct = default);

    // Sessions & RBAC (P1.4)
    Task<List<AdminSessionDto>> GetSessionsAsync(CancellationToken ct = default);
    Task<bool> RevokeSessionAsync(Guid sessionId, CancellationToken ct = default);
    Task<List<AdminRoleDto>> GetRolesAsync(CancellationToken ct = default);
    Task<AdminRoleDto> SaveRoleAsync(SaveAdminRoleRequest request, string assignedBy, CancellationToken ct = default);

    // AI Governance & LLM Management (P2.1)
    Task<List<AiPromptDto>> GetAiPromptsAsync(CancellationToken ct = default);
    Task<AiPromptDto> SaveAiPromptAsync(SaveAiPromptRequest request, string updatedBy, CancellationToken ct = default);
    Task<List<AiFeedbackDto>> GetAiFeedbackAsync(string? status = null, CancellationToken ct = default);
    Task<bool> ResolveAiFeedbackAsync(Guid id, ResolveAiFeedbackRequest request, CancellationToken ct = default);

    // User Reports & Support Tickets (P2.2)
    Task<List<SupportTicketDto>> GetTicketsAsync(string? status = null, CancellationToken ct = default);
    Task<SupportTicketDto?> UpdateTicketAsync(Guid id, UpdateTicketStatusRequest request, CancellationToken ct = default);

    // Feature Flags & Security Monitoring (P2.3)
    Task<List<FeatureFlagDto>> GetFeatureFlagsAsync(CancellationToken ct = default);
    Task<FeatureFlagDto> SaveFeatureFlagAsync(SaveFeatureFlagRequest request, string updatedBy, CancellationToken ct = default);
    Task<List<SecurityAlertDto>> GetSecurityAlertsAsync(CancellationToken ct = default);
    Task<bool> AcknowledgeSecurityAlertAsync(Guid id, string acknowledgedBy, CancellationToken ct = default);

    // Learning / Curriculum Management (P2.4)
    Task<List<LearningCurriculumDto>> GetCurriculumAsync(CancellationToken ct = default);
    Task<LearningCurriculumDto> SaveCurriculumItemAsync(SaveCurriculumItemRequest request, string author, CancellationToken ct = default);

    // Privacy & DSAR (P2.5)
    Task<List<PrivacyDsarDto>> GetDsarRequestsAsync(CancellationToken ct = default);
    Task<bool> UpdateDsarStatusAsync(Guid id, UpdateDsarStatusRequest request, string processedBy, CancellationToken ct = default);

    // Exchange Rate & Forex Management (P3)
    Task<List<ForexRateDto>> GetForexRatesAsync(CancellationToken ct = default);
    Task<ForexRateDto> SaveForexOverrideAsync(SaveForexOverrideRequest request, string overriddenBy, CancellationToken ct = default);
}

