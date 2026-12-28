using Investment.Application;
using Investment.Domain;
using Investment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Investment.Infrastructure.Services;

public sealed class CrawlerOrchestratorService : ICrawlerOrchestratorService
{
    private readonly InvestmentDbContext _db;
    private readonly IFacebookAdCrawlerService _adCrawler;
    private readonly IInvestmentAuditService _auditService;
    private readonly IDeepInvestigatorService _deepInvestigator;
    private readonly ILogger<CrawlerOrchestratorService> _logger;

    private const long CrawlAdvisoryLockKey = 8842101001L;

    public CrawlerOrchestratorService(
        InvestmentDbContext db,
        IFacebookAdCrawlerService adCrawler,
        IInvestmentAuditService auditService,
        IDeepInvestigatorService deepInvestigator,
        ILogger<CrawlerOrchestratorService> logger)
    {
        _db = db;
        _adCrawler = adCrawler;
        _auditService = auditService;
        _deepInvestigator = deepInvestigator;
        _logger = logger;
    }

    public async Task<CrawlJobRecord> RunCrawlAndInvestigatePipelineAsync(CancellationToken ct = default)
    {
        var lockAcquired = false;
        var conn = _db.Database.GetDbConnection();
        if (conn.State != System.Data.ConnectionState.Open)
        {
            await conn.OpenAsync(ct);
        }

        await using (var lockCmd = conn.CreateCommand())
        {
            lockCmd.CommandText = "SELECT pg_try_advisory_lock(@lockKey);";
            var param = lockCmd.CreateParameter();
            param.ParameterName = "@lockKey";
            param.Value = CrawlAdvisoryLockKey;
            lockCmd.Parameters.Add(param);
            lockAcquired = (bool)(await lockCmd.ExecuteScalarAsync(ct) ?? false);
        }

        if (!lockAcquired)
        {
            throw new InvalidOperationException("A crawl and investigation job is already running.");
        }

        var job = new CrawlJobRecord
        {
            Id = Guid.CreateVersion7(),
            StartedAt = DateTime.UtcNow,
            KeywordsSearched = "investment, halal profit, share crowdfunding, agro farm partner, monthly profit",
            Status = "RUNNING"
        };

        await _db.CrawlJobRecords.AddAsync(job, ct);
        await _db.SaveChangesAsync(ct);

        try
        {
            _logger.LogInformation("Starting Facebook Ad Library Crawl & Deep Investigation Pipeline...");

            var ads = (await _adCrawler.CrawlActiveAdsAsync(null, ct)).Take(6).ToList();
            job.TotalAdsDiscovered = ads.Count;

            int newLeadsCount = 0;

            foreach (var ad in ads)
            {
                // Check if this ad or company is already in database (Incremental crawl)
                var existingLead = await _db.InvestmentLeads
                    .FirstOrDefaultAsync(l => l.FacebookAdId == ad.AdId || l.RawText == ad.AdText, ct);

                if (existingLead != null)
                {
                    // Existing ad: Do not re-audit; mark as confirmed active on this crawl cycle
                    existingLead.IsCampaignActive = true;
                    existingLead.LastVerifiedActiveAt = DateTime.UtcNow;
                    if (string.IsNullOrWhiteSpace(existingLead.FacebookAdUrl) || existingLead.FacebookAdUrl.Contains(Uri.EscapeDataString(ad.PageName)))
                    {
                        existingLead.FacebookAdUrl = ResolveFacebookAdUrl(ad);
                    }
                    await _db.SaveChangesAsync(ct);
                    continue;
                }

                // Step 1: Initial screening & lead creation
                var request = new AuditOfferRequest(
                    RawText: ad.AdText,
                    CompanyName: ad.PageName,
                    SourceChannel: "Facebook Ad",
                    ContactInfo: ad.PhoneNumber
                );

                var lead = await _auditService.AuditAndSaveOfferAsync(request, null, ct);
                lead.FacebookAdId = ad.AdId;
                lead.FacebookPageId = ad.PageId;
                lead.ExternalWebsiteUrl = ad.PrimaryLinkUrl;
                lead.FacebookAdUrl = ResolveFacebookAdUrl(ad);
                lead.IsCampaignActive = true;
                lead.LastVerifiedActiveAt = DateTime.UtcNow;

                // Step 2: Full Deep Autonomous Investigation (/boost style)
                try
                {
                    var deepResult = await _deepInvestigator.ConductDeepInvestigationAsync(lead, ct);
                    lead.DeepInvestigationReportMarkdown = deepResult.MarkdownReport;
                    lead.DomainWhoisSummary = deepResult.DomainWhoisSummary;
                    lead.AppStorePackageSummary = deepResult.AppStorePackageSummary;
                    lead.ReputationSearchSummary = deepResult.ReputationSearchSummary;
                    lead.TrustScore = deepResult.UpdatedTrustScore;
                    lead.RiskLevel = deepResult.UpdatedRiskLevel;
                    lead.ShariahStatus = deepResult.UpdatedShariahStatus;
                    lead.LastDeepInvestigatedAt = DateTime.UtcNow;

                    if (lead.AuditReport != null)
                    {
                        lead.AuditReport.RecommendationSummary = deepResult.RecommendationSummary;
                        lead.AuditReport.ActionPlan = deepResult.ActionPlan;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Deep investigation failed for lead {LeadId}", lead.Id);
                }

                await _db.SaveChangesAsync(ct);
                newLeadsCount++;
            }

            job.NewDealsAudited = newLeadsCount;
            job.Status = "COMPLETED";
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            _logger.LogInformation("Crawl pipeline completed. Found {TotalAds} ads, audited {NewLeads} new deals.",
                job.TotalAdsDiscovered, job.NewDealsAudited);

            return job;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Crawl job failed.");
            job.Status = "FAILED";
            job.ErrorMessage = ex.Message;
            job.CompletedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            throw;
        }
        finally
        {
            if (lockAcquired)
            {
                try
                {
                    await using var unlockCmd = conn.CreateCommand();
                    unlockCmd.CommandText = "SELECT pg_advisory_unlock(@lockKey);";
                    var param = unlockCmd.CreateParameter();
                    param.ParameterName = "@lockKey";
                    param.Value = CrawlAdvisoryLockKey;
                    unlockCmd.Parameters.Add(param);
                    await unlockCmd.ExecuteScalarAsync(ct);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to release crawl advisory lock cleanly.");
                }
            }
        }
    }

    public async Task<WeeklyVerificationReport> VerifyActiveCampaignsWeeklyAsync(CancellationToken ct = default)
    {
        _logger.LogInformation("Starting Weekly Facebook Ad Campaign Re-Verification Cycle...");

        var allLeads = await _db.InvestmentLeads.ToListAsync(ct);
        int activeCount = 0;
        int inactiveCount = 0;
        var now = DateTime.UtcNow;

        foreach (var lead in allLeads)
        {
            // If an ad has not been verified/seen in recent cycles for more than 7 days, mark inactive
            var daysSinceVerification = lead.LastVerifiedActiveAt.HasValue
                ? (now - lead.LastVerifiedActiveAt.Value).TotalDays
                : (now - lead.CreatedAt).TotalDays;

            if (daysSinceVerification > 7)
            {
                lead.IsCampaignActive = false;
                if (lead.Status == "SCREENED")
                {
                    lead.Status = "EXPIRED";
                }
                inactiveCount++;
            }
            else
            {
                lead.IsCampaignActive = true;
                activeCount++;
            }
        }

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Weekly campaign re-verification finished: {Total} checked, {Active} active, {Inactive} expired.",
            allLeads.Count, activeCount, inactiveCount);

        return new WeeklyVerificationReport(
            TotalLeadsChecked: allLeads.Count,
            ActiveLeadsCount: activeCount,
            InactiveLeadsCount: inactiveCount,
            VerifiedAt: now
        );
    }

    public async Task<CrawlerStatusDto> GetStatusAsync(CancellationToken ct = default)
    {
        var lastJob = await _db.CrawlJobRecords
            .OrderByDescending(j => j.StartedAt)
            .FirstOrDefaultAsync(ct);

        var totalJobs = await _db.CrawlJobRecords.CountAsync(ct);
        var totalAds = await _db.CrawlJobRecords.SumAsync(j => j.TotalAdsDiscovered, ct);
        var totalLeads = await _db.InvestmentLeads.CountAsync(ct);
        var activeLeads = await _db.InvestmentLeads.CountAsync(l => l.IsCampaignActive, ct);

        var lastVerified = await _db.InvestmentLeads
            .Where(l => l.LastVerifiedActiveAt != null)
            .OrderByDescending(l => l.LastVerifiedActiveAt)
            .Select(l => l.LastVerifiedActiveAt)
            .FirstOrDefaultAsync(ct);

        var isRunning = await _db.CrawlJobRecords.AnyAsync(j => j.Status == "RUNNING", ct);

        return new CrawlerStatusDto(
            IsRunning: isRunning,
            LastRunAt: lastJob?.StartedAt,
            TotalJobsRun: totalJobs,
            TotalAdsDiscovered: totalAds,
            TotalLeadsSaved: totalLeads,
            LastError: lastJob?.ErrorMessage,
            LastWeeklyVerificationAt: lastVerified,
            ActiveLeadsCount: activeLeads
        );
    }

    public async Task<InvestmentLead> DeepInvestigateLeadAsync(Guid leadId, CancellationToken ct = default)
    {
        var lead = await _db.InvestmentLeads
            .Include(l => l.AuditReport)
            .FirstOrDefaultAsync(l => l.Id == leadId, ct);

        if (lead == null)
            throw new KeyNotFoundException($"Investment lead with ID '{leadId}' not found.");

        var deepResult = await _deepInvestigator.ConductDeepInvestigationAsync(lead, ct);

        lead.DeepInvestigationReportMarkdown = deepResult.MarkdownReport;
        lead.DomainWhoisSummary = deepResult.DomainWhoisSummary;
        lead.AppStorePackageSummary = deepResult.AppStorePackageSummary;
        lead.ReputationSearchSummary = deepResult.ReputationSearchSummary;
        lead.TrustScore = deepResult.UpdatedTrustScore;
        lead.RiskLevel = deepResult.UpdatedRiskLevel;
        lead.ShariahStatus = deepResult.UpdatedShariahStatus;
        lead.LastDeepInvestigatedAt = DateTime.UtcNow;

        if (lead.AuditReport != null)
        {
            lead.AuditReport.RecommendationSummary = deepResult.RecommendationSummary;
            lead.AuditReport.ActionPlan = deepResult.ActionPlan;
        }

        await _db.SaveChangesAsync(ct);
        return lead;
    }

    private static string ResolveFacebookAdUrl(FacebookAdSummary ad)
    {
        if (!string.IsNullOrWhiteSpace(ad.FacebookAdUrl))
            return ad.FacebookAdUrl;

        if (long.TryParse(ad.AdId, out _))
            return $"https://www.facebook.com/ads/library/?id={ad.AdId}";

        var text = (ad.PageName + " " + ad.AdText).ToLowerInvariant();
        string keyword = "investment";

        if (text.Contains("car") || text.Contains("drive") || text.Contains("vehicle") || text.Contains("showroom"))
            keyword = "car showroom investment";
        else if (text.Contains("agro") || text.Contains("farm") || text.Contains("cattle") || text.Contains("livestock"))
            keyword = "agro farm investment";
        else if (text.Contains("fish") || text.Contains("aqua"))
            keyword = "fish farming";
        else if (text.Contains("forex") || text.Contains("trading") || text.Contains("robot"))
            keyword = "forex trading";
        else if (text.Contains("hotel") || text.Contains("resort") || text.Contains("suite"))
            keyword = "hotel resort share";
        else if (text.Contains("e-commerce") || text.Contains("ecommerce") || text.Contains("logistics"))
            keyword = "ecommerce";
        else if (text.Contains("solar") || text.Contains("power") || text.Contains("energy"))
            keyword = "solar project";
        else if (text.Contains("poultry") || text.Contains("dairy"))
            keyword = "poultry farm";
        else if (text.Contains("gold") || text.Contains("bullion"))
            keyword = "gold investment";
        else if (text.Contains("cold storage"))
            keyword = "cold storage";

        return $"https://www.facebook.com/ads/library/?active_status=all&ad_type=all&country=BD&q={Uri.EscapeDataString(keyword)}&search_type=keyword_unordered";
    }
}
