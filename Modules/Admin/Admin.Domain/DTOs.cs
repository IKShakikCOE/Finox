namespace Admin.Domain;

public sealed class AdminStatsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int TotalTransactions { get; set; }
    public int TotalBanks { get; set; }
    public int TotalInsuranceCompanies { get; set; }
    public int TotalMutualFunds { get; set; }
    public int TotalArticles { get; set; }
    public int TotalPlatforms { get; set; }
}

public sealed class AdminUserDto
{
    public string Id { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool Enabled { get; set; } = true;
    public long? CreatedTimestamp { get; set; }
    public bool EmailVerified { get; set; } = true;
}

public sealed class TrackerMetaAdminDto
{
    public List<string> PaymentMethods { get; set; } = new();
    public List<string> IncomeCategories { get; set; } = new();
    public List<string> ExpenseCategories { get; set; } = new();
}

public sealed class SeedTableDto
{
    public string Name { get; set; } = string.Empty;
    public int RowCount { get; set; }
    public bool Seeded { get; set; }
}

public sealed class SeedStatusDto
{
    public DateTime? LastSeeded { get; set; }
    public List<SeedTableDto> Tables { get; set; } = new();
}

public sealed class UserGrowthDto
{
    public string Month { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class TransactionVolumeDto
{
    public string Month { get; set; } = string.Empty;
    public decimal Income { get; set; }
    public decimal Expense { get; set; }
}

public sealed class PopularProductDto
{
    public string Name { get; set; } = string.Empty;
    public int Views { get; set; }
    public string Category { get; set; } = string.Empty;
}

public sealed class ModuleUsageDto
{
    public string Module { get; set; } = string.Empty;
    public int ActiveUsers { get; set; }
    public int Percentage { get; set; }
}

public sealed class AnalyticsDataDto
{
    public List<UserGrowthDto> UserGrowth { get; set; } = new();
    public List<TransactionVolumeDto> TransactionVolume { get; set; } = new();
    public List<PopularProductDto> PopularProducts { get; set; } = new();
    public List<ModuleUsageDto> ModuleUsage { get; set; } = new();
}

public sealed class ToggleUserStatusRequest
{
    public bool Enabled { get; set; }
}

public sealed class ResetUserPasswordRequest
{
    public string Password { get; set; } = string.Empty;
}

public sealed class TriggerSeedRequest
{
    public List<string>? Tables { get; set; }
}

public sealed class RuleConfigDto
{
    public Guid Id { get; set; }
    public string RuleKey { get; set; } = string.Empty;
    public string Category { get; set; } = "GENERAL";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ConfigJson { get; set; } = "{}";
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
    public int Version { get; set; }
    public string? LastModifiedBy { get; set; }
    public DateTime LastModifiedAt { get; set; }
}

public sealed class SaveRuleConfigRequest
{
    public string RuleKey { get; set; } = string.Empty;
    public string Category { get; set; } = "GENERAL";
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ConfigJson { get; set; } = "{}";
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class FreshnessItemDto
{
    public string Category { get; set; } = string.Empty; // 'BANK' | 'FUND' | 'INSURANCE' | 'LEAD'
    public string EntityId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? SubTitle { get; set; }
    public DateTime LastUpdated { get; set; }
    public int DaysAgo { get; set; }
    public string Status { get; set; } = "FRESH"; // 'FRESH' | 'MODERATE' | 'STALE'
}

public sealed class FreshnessOverviewDto
{
    public int TotalTracked { get; set; }
    public int FreshCount { get; set; }
    public int ModerateCount { get; set; }
    public int StaleCount { get; set; }
    public List<FreshnessItemDto> Items { get; set; } = new();
}

public sealed class ScamShieldReviewDto
{
    public Guid Id { get; set; }
    public Guid LeadId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ReviewStatus { get; set; } = "PENDING";
    public int RiskScore { get; set; } = 50;
    public bool ChecklistRjscVerified { get; set; }
    public bool ChecklistBsecLicense { get; set; }
    public bool ChecklistBangladeshBankApproval { get; set; }
    public bool ChecklistTradeLicense { get; set; }
    public bool ChecklistTinBinVerified { get; set; }
    public string? InvestigationNotes { get; set; }
    public string? EvidenceUrlsJson { get; set; }
    public string? ClaimedReturns { get; set; }
    public string? FacebookAdUrl { get; set; }
    public string? ExternalWebsiteUrl { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public sealed class UpdateScamReviewRequest
{
    public string ReviewStatus { get; set; } = "PENDING";
    public int RiskScore { get; set; } = 50;
    public bool ChecklistRjscVerified { get; set; }
    public bool ChecklistBsecLicense { get; set; }
    public bool ChecklistBangladeshBankApproval { get; set; }
    public bool ChecklistTradeLicense { get; set; }
    public bool ChecklistTinBinVerified { get; set; }
    public string? InvestigationNotes { get; set; }
    public string? EvidenceUrlsJson { get; set; }
}

public sealed class AdminSessionDto
{
    public Guid Id { get; set; }
    public string AdminUserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = "SuperAdmin";
    public string IpAddress { get; set; } = string.Empty;
    public string UserAgent { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastActiveAt { get; set; }
    public bool IsRevoked { get; set; }
    public bool TwoFactorVerified { get; set; }
}

public sealed class AdminRoleDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = new();
    public bool TwoFactorEnforced { get; set; }
    public DateTime AssignedAt { get; set; }
    public string AssignedBy { get; set; } = string.Empty;
}

public sealed class SaveAdminRoleRequest
{
    public string UserId { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public List<string> Permissions { get; set; } = new();
    public bool TwoFactorEnforced { get; set; } = true;
}

public sealed class AiPromptDto
{
    public Guid Id { get; set; }
    public string PromptKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string SystemPrompt { get; set; } = string.Empty;
    public string ModelName { get; set; } = "gemini-2.5-flash";
    public double Temperature { get; set; } = 0.2;
    public int MaxTokens { get; set; } = 2048;
    public string Version { get; set; } = "v1.0";
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class SaveAiPromptRequest
{
    public string PromptKey { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string SystemPrompt { get; set; } = string.Empty;
    public string ModelName { get; set; } = "gemini-2.5-flash";
    public double Temperature { get; set; } = 0.2;
    public int MaxTokens { get; set; } = 2048;
    public string Version { get; set; } = "v1.0";
    public bool IsActive { get; set; } = true;
}

public sealed class AiFeedbackDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string PromptKey { get; set; } = string.Empty;
    public string UserQuery { get; set; } = string.Empty;
    public string ModelResponse { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? FeedbackTag { get; set; }
    public string? UserComment { get; set; }
    public string Status { get; set; } = "PENDING_REVIEW";
    public DateTime CreatedAt { get; set; }
    public string? AdminNotes { get; set; }
}

public sealed class ResolveAiFeedbackRequest
{
    public string Status { get; set; } = "RESOLVED";
    public string? AdminNotes { get; set; }
}

public sealed class SupportTicketDto
{
    public Guid Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "MEDIUM";
    public string Status { get; set; } = "OPEN";
    public string? ResolutionNotes { get; set; }
    public string? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
}

public sealed class UpdateTicketStatusRequest
{
    public string Status { get; set; } = "IN_PROGRESS";
    public string? ResolutionNotes { get; set; }
    public string? AssignedTo { get; set; }
}

public sealed class FeatureFlagDto
{
    public Guid Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public int RolloutPercentage { get; set; } = 100;
    public string TargetAudience { get; set; } = "ALL";
    public DateTime UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
}

public sealed class SaveFeatureFlagRequest
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public int RolloutPercentage { get; set; } = 100;
    public string TargetAudience { get; set; } = "ALL";
}

public sealed class SecurityAlertDto
{
    public Guid Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string Severity { get; set; } = "MEDIUM";
    public string Description { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? TargetUserId { get; set; }
    public bool IsAcknowledged { get; set; }
    public DateTime DetectedAt { get; set; }
    public string? AcknowledgedBy { get; set; }
}

public sealed class LearningCurriculumDto
{
    public Guid Id { get; set; }
    public int StageNumber { get; set; }
    public string StageTitle { get; set; } = string.Empty;
    public string LessonTitle { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public int EstimatedMinutes { get; set; }
    public int RewardPoints { get; set; }
    public string Status { get; set; } = "DRAFT";
    public DateTime UpdatedAt { get; set; }
    public string? Author { get; set; }
}

public sealed class SaveCurriculumItemRequest
{
    public int StageNumber { get; set; }
    public string StageTitle { get; set; } = string.Empty;
    public string LessonTitle { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public int EstimatedMinutes { get; set; } = 5;
    public int RewardPoints { get; set; } = 50;
    public string Status { get; set; } = "DRAFT";
}

public sealed class PrivacyDsarDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string RequestType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ProcessedBy { get; set; }
    public string? DownloadUrl { get; set; }
    public string? AdminNotes { get; set; }
}

public sealed class UpdateDsarStatusRequest
{
    public string Status { get; set; } = "COMPLETED";
    public string? DownloadUrl { get; set; }
    public string? AdminNotes { get; set; }
}

public sealed class ForexRateDto
{
    public Guid Id { get; set; }
    public string CurrencyPair { get; set; } = string.Empty;
    public decimal OfficialRate { get; set; }
    public decimal? OverrideRate { get; set; }
    public bool IsManualOverrideActive { get; set; }
    public string FeedSource { get; set; } = string.Empty;
    public DateTime LastFetchedAt { get; set; }
    public DateTime? OverrideUntil { get; set; }
    public string? OverrideReason { get; set; }
}

public sealed class SaveForexOverrideRequest
{
    public string CurrencyPair { get; set; } = string.Empty;
    public decimal? OverrideRate { get; set; }
    public bool IsManualOverrideActive { get; set; }
    public string? OverrideReason { get; set; }
    public DateTime? OverrideUntil { get; set; }
}

public sealed class PendingTasksDto
{
    public int PendingScams { get; set; }
    public int OpenTickets { get; set; }
    public int PendingRuleReviews { get; set; }
    public int UnresolvedAiFeedback { get; set; }
    public int PendingDsarRequests { get; set; }
}

public sealed class RiskAlertsDto
{
    public int StaleEntitiesCount { get; set; }
    public int SecurityAlertsCount { get; set; }
    public int ActiveSessionsCount { get; set; }
    public int EmergencyFlagsCount { get; set; }
    public bool IsMaintenanceModeActive { get; set; }
    public bool IsForexOverrideActive { get; set; }
}

public sealed class UserDemographicsDto
{
    public int TotalUsers { get; set; }
    public int ActiveUsers { get; set; }
    public int NewUsersThisWeek { get; set; }
    public int ExpatUsers { get; set; }
    public int ResidentUsers { get; set; }
}

public sealed class RecentActivityDto
{
    public string Id { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TimeAgo { get; set; } = string.Empty;
    public DateTime Timestamp { get; set; }
}

public sealed class AdminDashboardSummaryDto
{
    public PendingTasksDto PendingTasks { get; set; } = new();
    public RiskAlertsDto RiskAlerts { get; set; } = new();
    public UserDemographicsDto UserDemographics { get; set; } = new();
    public AdminStatsDto SystemStats { get; set; } = new();
    public List<RecentActivityDto> RecentActivities { get; set; } = new();
}



