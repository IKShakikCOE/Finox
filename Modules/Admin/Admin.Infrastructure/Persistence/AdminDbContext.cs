using Admin.Domain;
using Microsoft.EntityFrameworkCore;

namespace Admin.Infrastructure.Persistence;

public class AdminDbContext : DbContext
{
    public AdminDbContext(DbContextOptions<AdminDbContext> options)
        : base(options)
    {
    }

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

        modelBuilder.Entity<Announcement>(a =>
        {
            a.ToTable("admin_announcements");
            a.HasKey(x => x.Id);
            a.Property(x => x.Title).HasMaxLength(250).IsRequired();
            a.Property(x => x.Type).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<AuditLog>(a =>
        {
            a.ToTable("admin_audit_logs");
            a.HasKey(x => x.Id);
            a.Property(x => x.Action).HasMaxLength(100).IsRequired();
            a.Property(x => x.Resource).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<SystemMetadata>(s =>
        {
            s.ToTable("admin_system_metadata");
            s.HasKey(x => x.Id);
            s.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<RuleConfig>(r =>
        {
            r.ToTable("admin_rule_configs");
            r.HasKey(x => x.Id);
            r.HasIndex(x => x.RuleKey);
            r.Property(x => x.RuleKey).HasMaxLength(100).IsRequired();
            r.Property(x => x.Category).HasMaxLength(50).IsRequired();
            r.Property(x => x.Title).HasMaxLength(250).IsRequired();
        });

        modelBuilder.Entity<FreshnessAuditRecord>(f =>
        {
            f.ToTable("admin_freshness_audit");
            f.HasKey(x => x.Id);
            f.HasIndex(x => new { x.EntityCategory, x.EntityId });
        });

        modelBuilder.Entity<ScamShieldReviewItem>(s =>
        {
            s.ToTable("admin_scam_shield_reviews");
            s.HasKey(x => x.Id);
            s.HasIndex(x => x.LeadId).IsUnique();
            s.Property(x => x.ReviewStatus).HasMaxLength(50).IsRequired();
        });

        modelBuilder.Entity<AdminSession>(s =>
        {
            s.ToTable("admin_sessions");
            s.HasKey(x => x.Id);
            s.HasIndex(x => x.AdminUserId);
        });

        modelBuilder.Entity<AdminRoleAssignment>(r =>
        {
            r.ToTable("admin_roles");
            r.HasKey(x => x.Id);
            r.HasIndex(x => x.UserId).IsUnique();
        });

        modelBuilder.Entity<AiPromptConfig>(p =>
        {
            p.ToTable("admin_ai_prompts");
            p.HasKey(x => x.Id);
            p.HasIndex(x => x.PromptKey);
        });

        modelBuilder.Entity<AiFeedbackItem>(f =>
        {
            f.ToTable("admin_ai_feedback");
            f.HasKey(x => x.Id);
        });

        modelBuilder.Entity<SupportTicket>(t =>
        {
            t.ToTable("admin_support_tickets");
            t.HasKey(x => x.Id);
            t.HasIndex(x => x.TicketNumber).IsUnique();
        });

        modelBuilder.Entity<FeatureFlag>(f =>
        {
            f.ToTable("admin_feature_flags");
            f.HasKey(x => x.Id);
            f.HasIndex(x => x.Key).IsUnique();
        });

        modelBuilder.Entity<SecurityAlert>(s =>
        {
            s.ToTable("admin_security_alerts");
            s.HasKey(x => x.Id);
        });

        modelBuilder.Entity<LearningCurriculumItem>(c =>
        {
            c.ToTable("admin_learning_curriculum");
            c.HasKey(x => x.Id);
        });

        modelBuilder.Entity<PrivacyDsarRequest>(p =>
        {
            p.ToTable("admin_privacy_requests");
            p.HasKey(x => x.Id);
        });

        modelBuilder.Entity<ForexRateRecord>(r =>
        {
            r.ToTable("admin_forex_rates");
            r.HasKey(x => x.Id);
            r.HasIndex(x => x.CurrencyPair).IsUnique();
        });
    }
}
