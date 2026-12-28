using Admin.Domain;
using Microsoft.EntityFrameworkCore;

namespace Admin.Infrastructure.Persistence;

public class AdminDbContext : DbContext
{
    public AdminDbContext(DbContextOptions<AdminDbContext> options) : base(options) { }

    public DbSet<Announcement> Announcements => Set<Announcement>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<SystemMetadata> SystemMetadata => Set<SystemMetadata>();
    public DbSet<RuleConfig> RuleConfigs => Set<RuleConfig>();
    public DbSet<FreshnessAuditRecord> FreshnessAuditRecords => Set<FreshnessAuditRecord>();
    public DbSet<ScamShieldReviewItem> ScamShieldReviews => Set<ScamShieldReviewItem>();
    public DbSet<AdminSession> AdminSessions => Set<AdminSession>();
    public DbSet<AdminRoleAssignment> AdminRoles => Set<AdminRoleAssignment>();
    public DbSet<AiPromptConfig> AiPrompts => Set<AiPromptConfig>();
    public DbSet<AiFeedbackItem> AiFeedback => Set<AiFeedbackItem>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();
    public DbSet<FeatureFlag> FeatureFlags => Set<FeatureFlag>();
    public DbSet<SecurityAlert> SecurityAlerts => Set<SecurityAlert>();
    public DbSet<LearningCurriculumItem> LearningCurriculum => Set<LearningCurriculumItem>();
    public DbSet<PrivacyDsarRequest> PrivacyDsarRequests => Set<PrivacyDsarRequest>();
    public DbSet<ForexRateRecord> ForexRates => Set<ForexRateRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.HasDefaultSchema("admin");

        modelBuilder.Entity<Announcement>(a =>
        {
            a.ToTable("announcements");
            a.HasKey(x => x.Id);
            a.Property(x => x.Title).HasMaxLength(250).IsRequired();
            a.Property(x => x.Type).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(a =>
        {
            a.ToTable("audit_logs");
            a.HasKey(x => x.Id);
            a.Property(x => x.Action).HasMaxLength(100).IsRequired();
            a.Property(x => x.Resource).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<SystemMetadata>(s =>
        {
            s.ToTable("system_metadata");
            s.HasKey(x => x.Id);
            s.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<RuleConfig>(r =>
        {
            r.ToTable("rule_configs");
            r.HasKey(x => x.Id);
            r.HasIndex(x => new { x.RuleKey, x.Version }).IsUnique();
            r.Property(x => x.RuleKey).HasMaxLength(100).IsRequired();
            r.Property(x => x.Category).HasMaxLength(50).IsRequired();
            r.Property(x => x.Title).HasMaxLength(250).IsRequired();
            r.Property(x => x.ConfigJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<FreshnessAuditRecord>(f =>
        {
            f.ToTable("freshness_audits");
            f.HasKey(x => x.Id);
            f.HasIndex(x => new { x.EntityCategory, x.EntityId });
        });

        modelBuilder.Entity<ScamShieldReviewItem>(s =>
        {
            s.ToTable("scam_shield_reviews");
            s.HasKey(x => x.Id);
            s.HasIndex(x => x.LeadId).IsUnique();
            s.Property(x => x.ReviewStatus).HasMaxLength(50).IsRequired();
            s.Property(x => x.EvidenceUrlsJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<AdminSession>(s =>
        {
            s.ToTable("sessions");
            s.HasKey(x => x.Id);
            s.HasIndex(x => x.AdminUserId);
        });

        modelBuilder.Entity<AdminRoleAssignment>(r =>
        {
            r.ToTable("role_assignments");
            r.HasKey(x => x.Id);
            r.HasIndex(x => new { x.UserId, x.Role }).IsUnique();
            r.Property(x => x.PermissionsJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<AiPromptConfig>(p =>
        {
            p.ToTable("ai_prompts");
            p.HasKey(x => x.Id);
            p.HasIndex(x => new { x.PromptKey, x.Version }).IsUnique();
        });

        modelBuilder.Entity<AiFeedbackItem>(f =>
        {
            f.ToTable("ai_feedback");
            f.HasKey(x => x.Id);
        });

        modelBuilder.Entity<SupportTicket>(t =>
        {
            t.ToTable("support_tickets");
            t.HasKey(x => x.Id);
            t.HasIndex(x => x.TicketNumber).IsUnique();
        });

        modelBuilder.Entity<FeatureFlag>(f =>
        {
            f.ToTable("feature_flags");
            f.HasKey(x => x.Id);
            f.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<SecurityAlert>(s =>
        {
            s.ToTable("security_alerts");
            s.HasKey(x => x.Id);
        });

        modelBuilder.Entity<LearningCurriculumItem>(c =>
        {
            c.ToTable("learning_curriculum");
            c.HasKey(x => x.Id);
        });

        modelBuilder.Entity<PrivacyDsarRequest>(p =>
        {
            p.ToTable("privacy_dsar_requests");
            p.HasKey(x => x.Id);
        });

        modelBuilder.Entity<ForexRateRecord>(r =>
        {
            r.ToTable("forex_rates");
            r.HasKey(x => x.Id);
            r.HasIndex(x => x.CurrencyPair).IsUnique();
            r.Property(x => x.OfficialRate).HasPrecision(18, 6);
            r.Property(x => x.OverrideRate).HasPrecision(18, 6);
        });
    }
}
