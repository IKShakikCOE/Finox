namespace Admin.Domain;

public sealed class Announcement
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "INFO"; // 'INFO' | 'WARNING' | 'SUCCESS' | 'ERROR'
    public bool Active { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ExpiresAt { get; set; }
    public string? CreatedBy { get; set; }
}

public sealed class AuditLog
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Resource { get; set; } = string.Empty;
    public string? ResourceId { get; set; }
    public string? Details { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
}

public sealed class SystemMetadata
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}

public sealed class RuleConfig
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string RuleKey { get; set; } = string.Empty;
    public string Category { get; set; } = "GENERAL"; // 'TAX' | 'SAVINGS' | 'ZAKAT' | 'MACRO'
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ConfigJson { get; set; } = "{}";
    public DateTime EffectiveFrom { get; set; } = DateTime.UtcNow;
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public int Version { get; set; } = 1;
    public string? LastModifiedBy { get; set; }
    public DateTime LastModifiedAt { get; set; } = DateTime.UtcNow;
}

public sealed class FreshnessAuditRecord
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string EntityCategory { get; set; } = string.Empty; // 'BANK' | 'BANK_PRODUCT' | 'MUTUAL_FUND' | 'AMC' | 'INSURANCE' | 'INVESTMENT_LEAD'
    public string EntityId { get; set; } = string.Empty;
    public string EntityName { get; set; } = string.Empty;
    public DateTime LastVerifiedAt { get; set; } = DateTime.UtcNow;
    public string VerifiedBy { get; set; } = "System";
    public string? Notes { get; set; }
}

public sealed class ScamShieldReviewItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid LeadId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string ReviewStatus { get; set; } = "PENDING"; // 'PENDING' | 'UNDER_REVIEW' | 'VERIFIED_LEGIT' | 'SUSPICIOUS' | 'CONFIRMED_SCAM' | 'SHUTDOWN'
    public int RiskScore { get; set; } = 50;
    public bool ChecklistRjscVerified { get; set; }
    public bool ChecklistBsecLicense { get; set; }
    public bool ChecklistBangladeshBankApproval { get; set; }
    public bool ChecklistTradeLicense { get; set; }
    public bool ChecklistTinBinVerified { get; set; }
    public string? InvestigationNotes { get; set; }
    public string? EvidenceUrlsJson { get; set; }
    public string? ReviewedBy { get; set; }
    public DateTime? ReviewedAt { get; set; }
}

public sealed class AdminSession
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid AdminUserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = "SuperAdmin"; // 'SuperAdmin' | 'ComplianceOfficer' | 'RiskAnalyst' | 'ContentManager' | 'SupportAgent'
    public string IpAddress { get; set; } = "127.0.0.1";
    public string UserAgent { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime LastActiveAt { get; set; } = DateTime.UtcNow;
    public bool IsRevoked { get; set; } = false;
    public bool TwoFactorVerified { get; set; } = true;
}

public sealed class AdminRoleAssignment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = "ComplianceOfficer";
    public string PermissionsJson { get; set; } = "[]";
    public bool TwoFactorEnforced { get; set; } = true;
    public DateTime AssignedAt { get; set; } = DateTime.UtcNow;
    public string AssignedBy { get; set; } = "SuperAdmin";
}

public sealed class AiPromptConfig
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string PromptKey { get; set; } = string.Empty; // 'FINANCIAL_ADVISOR' | 'SCAM_INVESTIGATOR' | 'TAX_ASSESSOR' | 'ZAKAT_CALCULATOR'
    public string Title { get; set; } = string.Empty;
    public string SystemPrompt { get; set; } = string.Empty;
    public string ModelName { get; set; } = "gemini-2.5-flash";
    public double Temperature { get; set; } = 0.2;
    public int MaxTokens { get; set; } = 2048;
    public string Version { get; set; } = "v1.0";
    public bool IsActive { get; set; } = true;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}

public sealed class AiFeedbackItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public string PromptKey { get; set; } = string.Empty;
    public string UserQuery { get; set; } = string.Empty;
    public string ModelResponse { get; set; } = string.Empty;
    public int Rating { get; set; } = 1; // 1 to 5 (1 = thumbs down)
    public string? FeedbackTag { get; set; } // 'HALLUCINATION' | 'INCORRECT_RATE' | 'UNHELPFUL' | 'VIOLATION'
    public string? UserComment { get; set; }
    public string Status { get; set; } = "PENDING_REVIEW"; // 'PENDING_REVIEW' | 'REVIEWED_FLAGGED' | 'RESOLVED'
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? AdminNotes { get; set; }
}

public sealed class SupportTicket
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string TicketNumber { get; set; } = string.Empty;
    public Guid UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string Category { get; set; } = "DATA_INACCURACY"; // 'DATA_INACCURACY' | 'SCAM_REPORT' | 'ACCOUNT_ISSUE' | 'FEATURE_REQUEST'
    public string Subject { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = "MEDIUM"; // 'LOW' | 'MEDIUM' | 'HIGH' | 'CRITICAL'
    public string Status { get; set; } = "OPEN"; // 'OPEN' | 'IN_PROGRESS' | 'RESOLVED' | 'REJECTED'
    public string? ResolutionNotes { get; set; }
    public string? AssignedTo { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}

public sealed class FeatureFlag
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsEnabled { get; set; } = true;
    public int RolloutPercentage { get; set; } = 100;
    public string TargetAudience { get; set; } = "ALL"; // 'ALL' | 'BETA_USERS' | 'ADMINS_ONLY'
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? UpdatedBy { get; set; }
}

public sealed class SecurityAlert
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string EventType { get; set; } = string.Empty; // 'FAILED_LOGIN_SPIKE' | 'SUSPICIOUS_IP' | 'BULK_DATA_EXPORT' | 'PRIVILEGE_ESCALATION'
    public string Severity { get; set; } = "MEDIUM"; // 'INFO' | 'MEDIUM' | 'HIGH' | 'CRITICAL'
    public string Description { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public Guid? TargetUserId { get; set; }
    public bool IsAcknowledged { get; set; } = false;
    public DateTime DetectedAt { get; set; } = DateTime.UtcNow;
    public string? AcknowledgedBy { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
}

public sealed class LearningCurriculumItem
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public int StageNumber { get; set; } = 1;
    public string StageTitle { get; set; } = string.Empty; // e.g. 'Stage 1: Emergency Fund'
    public string LessonTitle { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string ContentMarkdown { get; set; } = string.Empty;
    public int EstimatedMinutes { get; set; } = 5;
    public int RewardPoints { get; set; } = 50;
    public string Status { get; set; } = "DRAFT"; // 'DRAFT' | 'IN_REVIEW' | 'PUBLISHED'
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? Author { get; set; }
}

public sealed class PrivacyDsarRequest
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public string UserEmail { get; set; } = string.Empty;
    public string RequestType { get; set; } = "DATA_EXPORT"; // 'DATA_EXPORT' | 'ACCOUNT_DELETE'
    public string Status { get; set; } = "PENDING"; // 'PENDING' | 'PROCESSING' | 'COMPLETED' | 'REJECTED'
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public string? ProcessedBy { get; set; }
    public string? DownloadUrl { get; set; }
    public string? AdminNotes { get; set; }
}

public sealed class ForexRateRecord
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string CurrencyPair { get; set; } = "USD/BDT";
    public decimal OfficialRate { get; set; } = 122.50m;
    public decimal? OverrideRate { get; set; }
    public bool IsManualOverrideActive { get; set; } = false;
    public string FeedSource { get; set; } = "Bangladesh Bank API";
    public DateTime LastFetchedAt { get; set; } = DateTime.UtcNow;
    public DateTime? OverrideUntil { get; set; }
    public string? OverrideReason { get; set; }
    public string? OverriddenBy { get; set; }
}


