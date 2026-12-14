using System.Text.Json;
using Investment.Domain;
using Microsoft.EntityFrameworkCore;

namespace Investment.Infrastructure.Persistence;

public static class InvestmentSeeder
{
    public static async Task SeedAsync(DbContext db)
    {
        if (db is not InvestmentDbContext invDb) return;

        if (await invDb.InvestmentLeads.AnyAsync()) return;

        var now = DateTime.UtcNow;

        // 1. Micro Capital (Aquarium Fish Harvest Project)
        var lead1Id = Guid.Parse("11111111-1111-1111-1111-111111111101");
        var lead1 = new InvestmentLead
        {
            Id = lead1Id,
            CompanyName = "Micro Capital",
            Industry = "Aquaculture & Fish",
            OfferSummary = "Aquarium fish harvest project offering BDT 2,200-2,800 monthly profit on a BDT 15,000 share.",
            RawText = "Aquarium Fish Harvest Project | APP FLASH OFFER. Share price: BDT 15,000. Monthly profit: BDT 2,200-2,800. Purchase via MicroCapital App. WhatsApp: 01710-286515",
            SourceChannel = "Facebook Ad",
            ContactInfo = "01710-286515 | www.microcapitalbd.com",
            Location = "Online / Satkhira",
            MinimumInvestment = 15000m,
            PromisedMonthlyReturnPercent = 16.5m,
            PayoutFrequency = "End of term (6 months)",
            LockInPeriod = "6 Months",
            OfferedSecurity = "App Membership",
            TrustScore = 4,
            RiskLevel = "SCAM",
            ShariahStatus = "NON_COMPLIANT",
            Status = "REJECTED",
            CreatedAt = now.AddDays(-1),
            ExternalWebsiteUrl = "https://www.microcapitalbd.com",
            AppPackageName = "com.microcapitalbd.webapp",
            DomainWhoisSummary = "Domain: microcapitalbd.com | Registered: Jun 2026 (Namecheap) | Cloudflare masked | No RJSC record",
            AppStorePackageSummary = "Package: com.microcapitalbd.webapp | Publisher: ArchCode Solutions | Basic WebView wrapper (<100 downloads)",
            ReputationSearchSummary = "Online scam complaints reported; no BSEC Collective Investment Scheme (CIS) approval.",
            DeepInvestigationReportMarkdown = "# Forensic Investigation: Micro Capital\n**Trust Score:** 4/100 | **Risk:** SCAM\n\n## Summary\nPromises 14.6%-18.6% monthly (176%-224% annual) returns via an unverified WebView app.\n\n## Red Flags\n- Unrealistic annualized returns (Ponzi structure)\n- WebView app bypassing banking oversight\n- 6-month capital lock-in",
            LastDeepInvestigatedAt = now.AddDays(-1)
        };
        var report1 = new AuditReport
        {
            Id = Guid.NewGuid(),
            InvestmentLeadId = lead1Id,
            FinancialSanityScore = 2,
            FinancialSanityVerdict = "14.6%-18.6% monthly returns are unsustainable and indicate a Ponzi structure.",
            RegulatoryComplianceScore = 5,
            RegulatoryVerdict = "No RJSC or BSEC Collective Investment Scheme (CIS) authorization.",
            CashflowAndLockInScore = 8,
            CashflowVerdict = "6-month lock-in via an unregulated WebView app.",
            ShariahComplianceScore = 0,
            ShariahVerdict = "Guaranteed fixed return on principal constitutes Riba (interest).",
            RedFlagsJson = JsonSerializer.Serialize(new[]
            {
                "Unrealistic 176%-224% annualized return claim",
                "Unverified WebView app used for collections",
                "6-month full capital lock-in"
            }),
            VerifiedClaimsJson = JsonSerializer.Serialize(Array.Empty<string>()),
            RecommendationSummary = "Scam Alert: Do not invest or install the app.",
            ActionPlan = "1. Block the WhatsApp contact.\n2. Do not send funds or OTPs.",
            AuditedAt = now.AddDays(-1)
        };

        // 2. Haven Park (China Import Trading)
        var lead2Id = Guid.Parse("11111111-1111-1111-1111-111111111102");
        var lead2 = new InvestmentLead
        {
            Id = lead2Id,
            CompanyName = "Haven Park",
            Industry = "Import & E-Commerce",
            OfferSummary = "China import & e-commerce trading partnership offering 4%-6% monthly fixed profit.",
            RawText = "Haven Park Smart Trading & Import. Monthly profit 4%-6%. Security: stamp agreement & security cheque. 1-year contract. Office: South Banasree, Dhaka. Hotline: 01711-999872",
            SourceChannel = "Facebook Ad",
            ContactInfo = "01716-411838 / 01711-999872",
            Location = "South Banasree, Dhaka",
            MinimumInvestment = 100000m,
            PromisedMonthlyReturnPercent = 4.5m,
            PayoutFrequency = "Monthly",
            LockInPeriod = "1 Year",
            OfferedSecurity = "Stamp & Security Cheque",
            TrustScore = 18,
            RiskLevel = "SCAM",
            ShariahStatus = "NON_COMPLIANT",
            Status = "REJECTED",
            CreatedAt = now.AddDays(-2)
        };
        var report2 = new AuditReport
        {
            Id = Guid.NewGuid(),
            InvestmentLeadId = lead2Id,
            FinancialSanityScore = 15,
            FinancialSanityVerdict = "Guaranteed 4%-6% monthly (48%-72% annual) profit is unsustainable in e-commerce trading.",
            RegulatoryComplianceScore = 20,
            RegulatoryVerdict = "No NBFI or Bangladesh Bank license to collect public deposits.",
            CashflowAndLockInScore = 30,
            CashflowVerdict = "Personal security cheques provide weak legal protection if the entity defaults.",
            ShariahComplianceScore = 5,
            ShariahVerdict = "Fixed guaranteed profit on capital violates Shariah.",
            RedFlagsJson = JsonSerializer.Serialize(new[]
            {
                "Unsustainable 48%-72% annual profit promise",
                "Security cheques used for unregulated deposits",
                "No audited customs or financial statements"
            }),
            VerifiedClaimsJson = JsonSerializer.Serialize(new[] { "Physical office address listed in Banasree, Dhaka" }),
            RecommendationSummary = "High Ponzi Risk: Avoid fixed-profit trading deposit schemes.",
            ActionPlan = "1. Do not enter fixed-return agreements.\n2. Require audited financials before any partnership.",
            AuditedAt = now.AddDays(-2)
        };

        // 3. Taqwa Agro Farm
        var lead3Id = Guid.Parse("11111111-1111-1111-1111-111111111103");
        var lead3 = new InvestmentLead
        {
            Id = lead3Id,
            CompanyName = "Taqwa Agro Farm",
            Industry = "Agro & Livestock",
            OfferSummary = "Cattle & dairy crowdfunding with BDT 10,000 shares (150 shares) and 50% profit share.",
            RawText = "Taqwa Agro Farm: BDT 10,000 per share (150 shares). 50% profit distribution. First payout after 6 months, then quarterly. Farm: Satkhira & Khulna. Contact: +880 1793-483837",
            SourceChannel = "WhatsApp",
            ContactInfo = "+880 1793-483837",
            Location = "Dumuria, Khulna & Satkhira",
            MinimumInvestment = 10000m,
            PromisedMonthlyReturnPercent = 3.5m,
            PayoutFrequency = "Quarterly (after 6 months)",
            LockInPeriod = "2 Years",
            OfferedSecurity = "Stamp Agreement",
            TrustScore = 38,
            RiskLevel = "HIGH",
            ShariahStatus = "DOUBTFUL",
            Status = "REJECTED",
            CreatedAt = now.AddDays(-3)
        };
        var report3 = new AuditReport
        {
            Id = Guid.NewGuid(),
            InvestmentLeadId = lead3Id,
            FinancialSanityScore = 48,
            FinancialSanityVerdict = "Feed cost volatility and livestock disease risk make 3.5% monthly return uncertain.",
            RegulatoryComplianceScore = 30,
            RegulatoryVerdict = "No BSEC authorization for public crowdfunding shares.",
            CashflowAndLockInScore = 35,
            CashflowVerdict = "6-month initial payout delay and 2-year lock-in increase capital risk.",
            ShariahComplianceScore = 42,
            ShariahVerdict = "Loss-accounting and asset depreciation terms are unclear.",
            RedFlagsJson = JsonSerializer.Serialize(new[]
            {
                "Unregulated 150-share public crowdfunding pool",
                "6-month delay before first payout",
                "No livestock insurance coverage"
            }),
            VerifiedClaimsJson = JsonSerializer.Serialize(new[] { "Farm locations listed in Khulna and Satkhira" }),
            RecommendationSummary = "High Operational Risk: Avoid unregistered remote livestock crowdfunding.",
            ActionPlan = "1. Avoid unverified remote agro pools.\n2. Invest only in licensed or directly supervised ventures.",
            AuditedAt = now.AddDays(-3)
        };

        // 4. 313 Properties Ltd
        var lead4Id = Guid.Parse("11111111-1111-1111-1111-111111111104");
        var lead4 = new InvestmentLead
        {
            Id = lead4Id,
            CompanyName = "313 Properties Ltd",
            Industry = "Multi-business Agro/Transport Pool",
            OfferSummary = "Minimum BDT 100,000 investment with quarterly dividends and 3-year lock-in.",
            RawText = "313 Properties Ltd (Reg: C-162267). Minimum BDT 100,000. 50% investor, 40% management, 10% charity. 10% early exit fee before 3 years. Clause 9: investor subsidy required if capital drops below 90%. Office: Jatrabari, Dhaka.",
            SourceChannel = "WhatsApp",
            ContactInfo = "01785-654313 / 096-13660-313",
            Location = "Jatrabari, Dhaka",
            MinimumInvestment = 100000m,
            PromisedMonthlyReturnPercent = 2.8m,
            PayoutFrequency = "Quarterly (first payout after 6 months)",
            LockInPeriod = "3 Years",
            OfferedSecurity = "Signed Invoice & Receipt",
            TrustScore = 32,
            RiskLevel = "HIGH",
            ShariahStatus = "DOUBTFUL",
            Status = "REJECTED",
            CreatedAt = now.AddDays(-4)
        };
        var report4 = new AuditReport
        {
            Id = Guid.NewGuid(),
            InvestmentLeadId = lead4Id,
            FinancialSanityScore = 55,
            FinancialSanityVerdict = "Unrestricted multi-business capital rolling lacks dedicated project accounting.",
            RegulatoryComplianceScore = 45,
            RegulatoryVerdict = "RJSC registration (C-162267) exists, but private limited companies cannot solicit public deposits.",
            CashflowAndLockInScore = 15,
            CashflowVerdict = "Clause 9 forces investors to subsidize losses; Clause 12 imposes a 3-year lock-in with 10% exit penalty.",
            ShariahComplianceScore = 20,
            ShariahVerdict = "Forcing investors to top up capital on losses violates Mudarabah principles.",
            RedFlagsJson = JsonSerializer.Serialize(new[]
            {
                "Clause 9: Investors must subsidize losses below 90% capital",
                "Clause 12: 3-year mandatory lock-in with 10% exit penalty",
                "No investor voting or audit governance rights"
            }),
            VerifiedClaimsJson = JsonSerializer.Serialize(new[]
            {
                "RJSC registration C-162267",
                "Physical office in Jatrabari, Dhaka"
            }),
            RecommendationSummary = "Contractual Trap: Clauses 9 and 12 expose investors to severe downside.",
            ActionPlan = "1. Do not sign agreements containing loss-subsidy clauses.\n2. Avoid 3-year locked private pools.",
            AuditedAt = now.AddDays(-4)
        };

        // 5. Haatbazar Online
        var lead5Id = Guid.Parse("11111111-1111-1111-1111-111111111105");
        var lead5 = new InvestmentLead
        {
            Id = lead5Id,
            CompanyName = "Haatbazar Online",
            Industry = "Agro & Livestock",
            OfferSummary = "BDT 800+ monthly guaranteed passive income on BDT 10,000 investment (8%/month).",
            RawText = "Start with BDT 10,000 for BDT 800+ monthly guaranteed halal passive income on our 100-bigha agro project. Office: Gulshan, Dhaka. Contact: +880 1858-577771",
            SourceChannel = "WhatsApp",
            ContactInfo = "+880 1858-577771",
            Location = "Gulshan, Dhaka",
            MinimumInvestment = 10000m,
            PromisedMonthlyReturnPercent = 8.0m,
            PayoutFrequency = "Monthly",
            LockInPeriod = "Unspecified",
            OfferedSecurity = "Office Visit",
            TrustScore = 6,
            RiskLevel = "SCAM",
            ShariahStatus = "NON_COMPLIANT",
            Status = "REJECTED",
            CreatedAt = now.AddDays(-5)
        };
        var report5 = new AuditReport
        {
            Id = Guid.NewGuid(),
            InvestmentLeadId = lead5Id,
            FinancialSanityScore = 3,
            FinancialSanityVerdict = "BDT 800/month on BDT 10,000 equals 96% annual guaranteed return, which is unsustainable.",
            RegulatoryComplianceScore = 10,
            RegulatoryVerdict = "No verified land records or audited financials provided.",
            CashflowAndLockInScore = 12,
            CashflowVerdict = "Classic Ponzi payout rotation using incoming deposits.",
            ShariahComplianceScore = 0,
            ShariahVerdict = "Fixed guaranteed monthly profit constitutes Riba.",
            RedFlagsJson = JsonSerializer.Serialize(new[]
            {
                "96% annualized guaranteed return",
                "Unsolicited WhatsApp marketing",
                "No verifiable land deeds or audited records"
            }),
            VerifiedClaimsJson = JsonSerializer.Serialize(Array.Empty<string>()),
            RecommendationSummary = "Severe Ponzi Alert: 8% monthly return is unsustainable. Avoid immediately.",
            ActionPlan = "1. Block the sender.\n2. Do not transfer any funds.",
            AuditedAt = now.AddDays(-5)
        };

        // 6. Benchmark Halal Garment Production Unit
        var lead6Id = Guid.Parse("11111111-1111-1111-1111-111111111106");
        var lead6 = new InvestmentLead
        {
            Id = lead6Id,
            CompanyName = "Smart Textiles & Apparels Partnership (Benchmark)",
            Industry = "Garments & Textiles",
            OfferSummary = "Direct machinery & working capital partnership in an export-oriented knitwear unit.",
            RawText = "Physical Garment Manufacturing Partnership: RJSC-registered factory. Min unit: BDT 500,000. Profit sharing based on buyer LC orders (2.2%-2.8% avg monthly return). Musharakah deed, joint bank account, quarterly CA audit. Location: Konabari, Gazipur.",
            SourceChannel = "Offline",
            ContactInfo = "Factory Visit & Legal Advisor",
            Location = "Konabari Industrial Area, Gazipur",
            MinimumInvestment = 500000m,
            PromisedMonthlyReturnPercent = 2.5m,
            PayoutFrequency = "Monthly / Quarterly per shipment",
            LockInPeriod = "2 Years (6-month exit notice)",
            OfferedSecurity = "RJSC Share Transfer & Joint Bank Account",
            TrustScore = 92,
            RiskLevel = "LOW",
            ShariahStatus = "COMPLIANT",
            Status = "SHORTLISTED",
            CreatedAt = now.AddDays(-6)
        };
        var report6 = new AuditReport
        {
            Id = Guid.NewGuid(),
            InvestmentLeadId = lead6Id,
            FinancialSanityScore = 94,
            FinancialSanityVerdict = "2.2%-2.8% monthly (26%-33% annual) net return aligns with export knitwear margins.",
            RegulatoryComplianceScore = 90,
            RegulatoryVerdict = "RJSC incorporated, BGMEA/BKMEA listed, valid fire and trade licenses.",
            CashflowAndLockInScore = 88,
            CashflowVerdict = "Clear LC-backed buyer payment cycle with structured 6-month exit notice.",
            ShariahComplianceScore = 96,
            ShariahVerdict = "Follows audited Musharakah profit-and-loss sharing principles.",
            RedFlagsJson = JsonSerializer.Serialize(Array.Empty<string>()),
            VerifiedClaimsJson = JsonSerializer.Serialize(new[]
            {
                "RJSC registered and BGMEA listed factory",
                "Real LC and buyer work-order production",
                "Audited Musharakah profit/loss distribution",
                "Joint corporate bank account transparency"
            }),
            RecommendationSummary = "Gold Standard Benchmark: Sustainable real-economy manufacturing partnership.",
            ActionPlan = "1. Inspect the Gazipur factory floor and active orders.\n2. Execute registered RJSC partnership deed.",
            AuditedAt = now.AddDays(-6)
        };

        await invDb.InvestmentLeads.AddRangeAsync(lead1, lead2, lead3, lead4, lead5, lead6);
        await invDb.AuditReports.AddRangeAsync(report1, report2, report3, report4, report5, report6);
        await invDb.SaveChangesAsync();
    }
}
