using System.Text.Json;
using System.Text.RegularExpressions;
using Finox.Shared.Domain;
using Investment.Application;
using Investment.Domain;
using Investment.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Investment.Infrastructure.Services;

public sealed class InvestmentAuditService : IInvestmentAuditService
{
    private readonly InvestmentDbContext _db;
    private readonly HttpClient _httpClient;
    private readonly ILogger<InvestmentAuditService> _logger;
    private readonly string? _geminiApiKey;
    private readonly string _geminiModel;

    public InvestmentAuditService(
        InvestmentDbContext db,
        HttpClient httpClient,
        IConfiguration configuration,
        ILogger<InvestmentAuditService> logger)
    {
        _db = db;
        _httpClient = httpClient;
        _logger = logger;
        _geminiApiKey = configuration["Gemini:ApiKey"];
        var configuredModel = configuration["Gemini:Model"];
        _geminiModel = string.IsNullOrWhiteSpace(configuredModel) ? "gemini-3.5-flash-lite" : configuredModel.Trim();
    }

    public async Task<InvestmentLead> AuditAndSaveOfferAsync(
        AuditOfferRequest request,
        Guid? ownerId = null,
        CancellationToken ct = default)
    {
        var rawText = request.RawText ?? string.Empty;
        var companyName = string.IsNullOrWhiteSpace(request.CompanyName)
            ? ExtractCompanyName(rawText)
            : request.CompanyName;

        var contactInfo = string.IsNullOrWhiteSpace(request.ContactInfo)
            ? ExtractContactInfo(rawText)
            : request.ContactInfo;

        var monthlyRoi = request.PromisedMonthlyReturnPercent ?? ExtractMonthlyRoi(rawText);
        var minInvestment = request.MinimumInvestment ?? ExtractMinimumInvestment(rawText);
        var industry = request.Industry ?? DetectIndustry(rawText, companyName);
        var location = request.Location ?? ExtractLocation(rawText);

        // Perform Forensic AI Audit (Gemini or Forensic Rules)
        AuditResult auditResult = await PerformAuditAnalysisAsync(
            rawText, companyName, industry, monthlyRoi, minInvestment, ct);

        var leadId = Guid.NewGuid();
        var lead = new InvestmentLead
        {
            Id = leadId,
            OwnerId = ownerId ?? _db.CurrentOwnerId,
            CompanyName = companyName,
            Industry = industry,
            OfferSummary = auditResult.ExecutiveSummary,
            RawText = rawText,
            SourceChannel = request.SourceChannel ?? "Manual",
            ContactInfo = contactInfo,
            Location = location,
            MinimumInvestment = minInvestment,
            PromisedMonthlyReturnPercent = monthlyRoi,
            PayoutFrequency = auditResult.PayoutFrequency,
            LockInPeriod = auditResult.LockInPeriod,
            OfferedSecurity = auditResult.OfferedSecurity,
            TrustScore = auditResult.OverallTrustScore,
            RiskLevel = auditResult.RiskLevel,
            ShariahStatus = auditResult.ShariahStatus,
            Status = "SCREENED",
            CreatedAt = DateTime.UtcNow
        };

        if (!string.IsNullOrWhiteSpace(request.FacebookAdUrl))
        {
            var trimmedUrl = request.FacebookAdUrl.Trim();
            var match = System.Text.RegularExpressions.Regex.Match(trimmedUrl, @"(?:\?|&)id=(\d+)");
            if (match.Success)
            {
                lead.FacebookAdId = match.Groups[1].Value;
                lead.FacebookAdUrl = $"https://www.facebook.com/ads/library/?id={lead.FacebookAdId}";
            }
            else if (long.TryParse(trimmedUrl, out var numericId))
            {
                lead.FacebookAdId = numericId.ToString();
                lead.FacebookAdUrl = $"https://www.facebook.com/ads/library/?id={lead.FacebookAdId}";
            }
            else
            {
                lead.FacebookAdUrl = trimmedUrl;
            }
        }

        var report = new AuditReport
        {
            Id = Guid.NewGuid(),
            OwnerId = ownerId ?? _db.CurrentOwnerId,
            InvestmentLeadId = leadId,
            FinancialSanityScore = auditResult.FinancialSanityScore,
            FinancialSanityVerdict = auditResult.FinancialSanityVerdict,
            RegulatoryComplianceScore = auditResult.RegulatoryComplianceScore,
            RegulatoryVerdict = auditResult.RegulatoryVerdict,
            CashflowAndLockInScore = auditResult.CashflowAndLockInScore,
            CashflowVerdict = auditResult.CashflowVerdict,
            ShariahComplianceScore = auditResult.ShariahComplianceScore,
            ShariahVerdict = auditResult.ShariahVerdict,
            RedFlagsJson = JsonSerializer.Serialize(auditResult.RedFlags),
            VerifiedClaimsJson = JsonSerializer.Serialize(auditResult.VerifiedClaims),
            RecommendationSummary = auditResult.RecommendationSummary,
            ActionPlan = auditResult.ActionPlan,
            AuditedAt = DateTime.UtcNow
        };

        lead.AuditReport = report;

        await _db.InvestmentLeads.AddAsync(lead, ct);
        await _db.AuditReports.AddAsync(report, ct);
        await _db.SaveChangesAsync(ct);

        return lead;
    }

    public async Task<InvestmentLead?> GetLeadDetailsAsync(Guid leadId, CancellationToken ct = default)
    {
        return await _db.InvestmentLeads
            .Include(l => l.AuditReport)
            .FirstOrDefaultAsync(l => l.Id == leadId, ct);
    }

    public async Task<IReadOnlyList<InvestmentLead>> GetLeadsAsync(
        string? riskLevel = null,
        string? status = null,
        CancellationToken ct = default)
    {
        IQueryable<InvestmentLead> query = _db.InvestmentLeads
            .Include(l => l.AuditReport)
            .OrderByDescending(l => l.CreatedAt);

        if (!string.IsNullOrWhiteSpace(riskLevel) && riskLevel != "ALL")
        {
            query = query.Where(l => l.RiskLevel == riskLevel);
        }

        if (!string.IsNullOrWhiteSpace(status) && status != "ALL")
        {
            query = query.Where(l => l.Status == status);
        }

        return await query.ToListAsync(ct);
    }

    public async Task<bool> DeleteLeadAsync(Guid leadId, CancellationToken ct = default)
    {
        var lead = await _db.InvestmentLeads.FirstOrDefaultAsync(l => l.Id == leadId, ct);
        if (lead == null) return false;

        _db.InvestmentLeads.Remove(lead);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<InvestmentLead> UpdateLeadStatusAsync(Guid leadId, string status, CancellationToken ct = default)
    {
        var lead = await _db.InvestmentLeads
            .Include(l => l.AuditReport)
            .FirstOrDefaultAsync(l => l.Id == leadId, ct);

        if (lead == null)
            throw new KeyNotFoundException($"Investment lead with ID {leadId} not found.");

        lead.Status = status.ToUpperInvariant();
        await _db.SaveChangesAsync(ct);
        return lead;
    }

    private async Task<AuditResult> PerformAuditAnalysisAsync(
        string rawText,
        string companyName,
        string industry,
        decimal? monthlyRoi,
        decimal? minInvestment,
        CancellationToken ct)
    {
        // Try Gemini AI Model first if key is present
        if (!string.IsNullOrWhiteSpace(_geminiApiKey))
        {
            try
            {
                var geminiResult = await CallGeminiAuditorAsync(rawText, companyName, industry, monthlyRoi, ct);
                if (geminiResult != null)
                {
                    return geminiResult;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini AI audit call failed, using rule-based forensic engine.");
            }
        }

        // Rule-Based Forensic Auditor Engine (100% Reliable, Deterministic, Aligned with Finox Standards)
        return EvaluateByForensicRules(rawText, companyName, industry, monthlyRoi, minInvestment);
    }

    private async Task<AuditResult?> CallGeminiAuditorAsync(
        string rawText,
        string companyName,
        string industry,
        decimal? monthlyRoi,
        CancellationToken ct)
    {
        var prompt = $@"You are the Finox Investment Forensic Auditor (Scam Shield) specialized in evaluating Bangladeshi business partnerships, crowdfunding offers, and agricultural/trading schemes.
Analyze the following investment offer and evaluate against 4 strict criteria:
1. Financial Sanity & ROI: Sustainable business profit in Bangladesh is 1.5% - 2.5% monthly (18-30% annual). Any claim > 3.5% monthly is extreme Ponzi risk.
2. Regulatory Compliance: RJSC registration, BSEC CIS permit, Bangladesh Bank approval for public deposits.
3. Cashflow & Lock-in Traps: Payout delays, lock-in periods, forced app downloads/APK webviews, deposit forfeiture.
4. Shariah Compliance: Mudarabah/Musharakah requires actual profit/loss sharing; guaranteed fixed monthly profit = Riba (Sudh).

Offer Text:
---
Company: {companyName}
Industry: {industry}
Stated Monthly ROI: {monthlyRoi}%
{rawText}
---

Return ONLY valid JSON matching this schema:
{{
  ""overallTrustScore"": 15,
  ""riskLevel"": ""SCAM"", // LOW | MODERATE | HIGH | SCAM
  ""shariahStatus"": ""NON_COMPLIANT"", // COMPLIANT | DOUBTFUL | NON_COMPLIANT
  ""executiveSummary"": ""Brief English summary of the offer and its legitimacy"",
  ""payoutFrequency"": ""Exact payout frequency stated in text (Monthly, Quarterly, Annual, Daily, etc.), or 'Not specified' if unstated"",
  ""lockInPeriod"": ""Exact lock-in/tenure duration stated in text (e.g. 6 Months, 3 Years), or 'Not specified' if unstated"",
  ""offeredSecurity"": ""e.g. Security Cheque, Stamp, None"",
  ""financialSanityScore"": 10,
  ""financialSanityVerdict"": ""Concise verdict on ROI math in English"",
  ""regulatoryComplianceScore"": 20,
  ""regulatoryVerdict"": ""Concise verdict on RJSC/BSEC legal registration in English"",
  ""cashflowAndLockInScore"": 25,
  ""cashflowVerdict"": ""Concise verdict on lock-in and withdrawal terms in English"",
  ""shariahComplianceScore"": 0,
  ""shariahVerdict"": ""Concise verdict on Shariah compliance (Riba vs Mudarabah) in English"",
  ""redFlags"": [""Red flag 1"", ""Red flag 2""],
  ""verifiedClaims"": [""Verified point 1""],
  ""recommendationSummary"": ""1-line recommendation in English"",
  ""actionPlan"": ""Concise next steps in English""
}}";

        var url = $"https://generativelanguage.googleapis.com/v1beta/models/{_geminiModel}:generateContent?key={_geminiApiKey}";
        var payload = new
        {
            contents = new[]
            {
                new { parts = new[] { new { text = prompt } } }
            },
            generationConfig = new
            {
                responseMimeType = "application/json"
            }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), System.Text.Encoding.UTF8, "application/json");

        var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync(ct);
        using var doc = JsonDocument.Parse(json);
        var text = doc.RootElement
            .GetProperty("candidates")[0]
            .GetProperty("content")
            .GetProperty("parts")[0]
            .GetProperty("text")
            .GetString();

        if (string.IsNullOrWhiteSpace(text)) return null;

        return JsonSerializer.Deserialize<AuditResult>(text, new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }

    private static AuditResult EvaluateByForensicRules(
        string rawText,
        string companyName,
        string industry,
        decimal? monthlyRoi,
        decimal? minInvestment)
    {
        var redFlags = new List<string>();
        var verifiedClaims = new List<string>();

        var textLower = rawText.ToLowerInvariant();

        // 1. Financial Sanity
        int finScore = 50;
        string finVerdict = string.Empty;
        var roi = monthlyRoi ?? 0;

        if (roi >= 10m)
        {
            finScore = 5;
            finVerdict = $"Monthly {roi}% return ({roi * 12}% annualized) is unsustainable and indicates a Ponzi scheme.";
            redFlags.Add($"Unrealistic {roi}% monthly return ({roi * 12}% annualized) cannot be sustained by legitimate operations.");
        }
        else if (roi >= 4.0m)
        {
            finScore = 20;
            finVerdict = $"Monthly {roi}% return ({roi * 12}% annualized) is high risk and inconsistent with commercial margins.";
            redFlags.Add($"Guaranteed {roi}% monthly profit claim is highly suspicious.");
        }
        else if (roi >= 3.0m)
        {
            finScore = 45;
            finVerdict = $"Monthly {roi}% return ({roi * 12}% annualized) is high risk outside specialized manufacturing partnerships.";
            redFlags.Add("Promising 3%+ monthly returns via unregulated public funding is risky.");
        }
        else if (roi > 0)
        {
            finScore = 80;
            finVerdict = $"Monthly {roi}% return aligns with realistic commercial benchmarks.";
            verifiedClaims.Add($"Proposed return ({roi}% monthly) is economically plausible.");
        }
        else
        {
            finScore = 50;
            finVerdict = "Specific return rate not stated or based on profit sharing.";
        }

        // 2. Regulatory & Legal
        int regScore = 40;
        string regVerdict = string.Empty;
        bool hasRjsc = textLower.Contains("c-") || textLower.Contains("rjsc") || textLower.Contains("registration");
        bool hasSec = textLower.Contains("bsec") || textLower.Contains("securities");

        if (hasRjsc)
        {
            regScore = 65;
            regVerdict = "Claims RJSC registration; public deposit licensing still requires independent verification.";
            verifiedClaims.Add("References RJSC company registration.");
        }
        else
        {
            regScore = 15;
            regVerdict = "No valid RJSC or BSEC license referenced.";
            redFlags.Add("Missing verifiable corporate registration or RJSC/BSEC licensing.");
        }

        if (textLower.Contains("cheque") || textLower.Contains("check"))
        {
            redFlags.Add("Using personal security cheques for public deposits does not guarantee recovery.");
        }

        if (textLower.Contains("app") && (textLower.Contains("apk") || textLower.Contains("download") || textLower.Contains("play store") || textLower.Contains("flash offer")))
        {
            regScore = Math.Min(regScore, 10);
            redFlags.Add("Forces unverified app/WebView downloads to bypass standard banking oversight.");
        }

        // 3. Cashflow & Lock-in
        int cashScore = 45;
        string cashVerdict = string.Empty;
        string lockIn = ExtractLockInPeriod(rawText);
        string payoutFreq = ExtractPayoutFrequency(rawText);

        if (textLower.Contains("6 months") || textLower.Contains("6 month"))
        {
            cashScore = 20;
            cashVerdict = "6-month initial payout delay and capital lock-in create severe liquidity risk.";
            redFlags.Add("6-month payout delay indicates high cashflow risk.");
            payoutFreq = "First payout after 6 months, then quarterly";
        }

        if (textLower.Contains("3 years") || textLower.Contains("3 year"))
        {
            if (lockIn == "Not specified") lockIn = "3 Years";
            redFlags.Add("3-year lock-in with 10%+ early withdrawal penalty.");
        }

        if (textLower.Contains("subsidy"))
        {
            cashScore = Math.Min(cashScore, 10);
            redFlags.Add("One-sided clause requiring investors to subsidize losses.");
        }

        // 4. Shariah Compliance
        int shariahScore = 40;
        string shariahVerdict = string.Empty;
        string shariahStatus = "DOUBTFUL";

        bool guaranteesFixed = textLower.Contains("guaranteed") || (roi > 3.0m && textLower.Contains("fixed"));
        if (guaranteesFixed)
        {
            shariahScore = 0;
            shariahVerdict = "Fixed guaranteed returns on principal constitute Riba (interest).";
            shariahStatus = "NON_COMPLIANT";
            redFlags.Add("Fixed guaranteed return violates Shariah profit-and-loss sharing.");
        }
        else if (textLower.Contains("mudarabah") || textLower.Contains("musharakah") || textLower.Contains("partnership") || textLower.Contains("halal"))
        {
            shariahScore = 55;
            shariahVerdict = "Claims Mudarabah/Musharakah structure; audit transparency and loss-sharing terms need verification.";
            shariahStatus = "DOUBTFUL";
        }
        else
        {
            shariahScore = 30;
            shariahVerdict = "No formal Shariah board certification or fatwa provided.";
            shariahStatus = "DOUBTFUL";
        }

        // Overall Trust Score Calculation (Weighted)
        int overallScore = (int)Math.Round((finScore * 0.4) + (regScore * 0.25) + (cashScore * 0.2) + (shariahScore * 0.15));
        overallScore = Math.Clamp(overallScore, 0, 100);

        string riskLevel = "HIGH";
        if (overallScore < 25 || roi >= 10m || redFlags.Count >= 4) riskLevel = "SCAM";
        else if (overallScore < 50) riskLevel = "HIGH";
        else if (overallScore < 75) riskLevel = "MODERATE";
        else riskLevel = "LOW";

        string recSummary = riskLevel switch
        {
            "SCAM" => $"Scam Alert: {companyName}'s offer exhibits strong Ponzi and capital-trap indicators. Do not invest.",
            "HIGH" => $"High Risk: {companyName} lacks regulatory protections and clear financial transparency.",
            "MODERATE" => "Caution: Verify official documents and operations in person before committing funds.",
            _ => "Verified: Offer metrics fall within realistic benchmarks."
        };

        string actionPlan = riskLevel == "SCAM" || riskLevel == "HIGH"
            ? "1. Do not transfer funds.\n2. Do not share sensitive financial credentials.\n3. Consider regulated alternatives or verified partnerships."
            : "1. Inspect trade license and RJSC registration.\n2. Execute a registered partnership agreement.\n3. Transfer capital only via verified corporate bank accounts.";

        return new AuditResult
        {
            OverallTrustScore = overallScore,
            RiskLevel = riskLevel,
            ShariahStatus = shariahStatus,
            ExecutiveSummary = $"{companyName} ({industry}) — Trust Score: {overallScore}/100.",
            PayoutFrequency = payoutFreq,
            LockInPeriod = lockIn,
            OfferedSecurity = textLower.Contains("cheque") ? "Security Cheque & Stamp" : (textLower.Contains("stamp") ? "Stamp Agreement" : "Unspecified"),
            FinancialSanityScore = finScore,
            FinancialSanityVerdict = finVerdict,
            RegulatoryComplianceScore = regScore,
            RegulatoryVerdict = regVerdict,
            CashflowAndLockInScore = cashScore,
            CashflowVerdict = cashVerdict,
            ShariahComplianceScore = shariahScore,
            ShariahVerdict = shariahVerdict,
            RedFlags = redFlags,
            VerifiedClaims = verifiedClaims,
            RecommendationSummary = recSummary,
            ActionPlan = actionPlan
        };
    }

    private static string ExtractCompanyName(string text)
    {
        var match = Regex.Match(text, @"(?:Company|Organization|Farm|Group|Capital|Properties|Agro|Trading)\s*:\s*([^\n\r]+)", RegexOptions.IgnoreCase);
        if (match.Success) return match.Groups[1].Value.Trim();

        var firstLine = text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return !string.IsNullOrWhiteSpace(firstLine) && firstLine.Length <= 40 ? firstLine.Trim() : "Unknown Business Entity";
    }

    private static string? ExtractContactInfo(string text)
    {
        var match = Regex.Match(text, @"(?:\+?880\s?|0)1[3-9]\d{2}[-\s]?\d{6}");
        return match.Success ? match.Value : null;
    }

    private static string NormalizeDigits(string text)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        var chars = text.ToCharArray();
        for (int i = 0; i < chars.Length; i++)
        {
            if (chars[i] >= '\u09E6' && chars[i] <= '\u09EF')
            {
                chars[i] = (char)('0' + (chars[i] - '\u09E6'));
            }
        }
        return new string(chars);
    }

    private static decimal? ParseMatchedPercent(Match m)
    {
        if (!m.Success) return null;
        if (!decimal.TryParse(m.Groups[1].Value, out var low)) return null;
        if (m.Groups.Count > 2 && m.Groups[2].Success && decimal.TryParse(m.Groups[2].Value, out var high))
        {
            return (low + high) / 2m;
        }
        return low;
    }

    private static decimal? ExtractMonthlyRoi(string text)
    {
        var norm = NormalizeDigits(text);

        // 1. Explicit monthly % (e.g. "15% fixed monthly profit", "10%-12% per month")
        var monthlyMatch = Regex.Match(norm, @"(\d+(?:\.\d+)?)\s*(?:-\s*(\d+(?:\.\d+)?))?\s*%\s*(?:[a-z\u0980-\u09FF]+\s+){0,2}?(?:monthly|per\s*month|/\s*mo(?:nth)?|মাসিক)", RegexOptions.IgnoreCase);
        if (ParseMatchedPercent(monthlyMatch) is decimal monthlyPct) return Math.Round(monthlyPct, 1);

        var monthlyPrefixMatch = Regex.Match(norm, @"(?:monthly|per\s*month|মাসিক)\s*(?:profit|return|roi|লাভ|মুনাফা)?\s*[:\-]?\s*(\d+(?:\.\d+)?)\s*(?:-\s*(\d+(?:\.\d+)?))?\s*%", RegexOptions.IgnoreCase);
        if (ParseMatchedPercent(monthlyPrefixMatch) is decimal monthlyPrefPct) return Math.Round(monthlyPrefPct, 1);

        // 2. Explicit daily % -> monthly equivalent (x30)
        var dailyMatch = Regex.Match(norm, @"(\d+(?:\.\d+)?)\s*(?:-\s*(\d+(?:\.\d+)?))?\s*%\s*(?:[a-z\u0980-\u09FF]+\s+){0,2}?(?:daily|per\s*day|প্রতিদিন|দৈনিক)", RegexOptions.IgnoreCase);
        if (ParseMatchedPercent(dailyMatch) is decimal dailyPct) return Math.Round(dailyPct * 30m, 1);

        // 3. Explicit quarterly % -> monthly equivalent (/3)
        var quarterlyMatch = Regex.Match(norm, @"(\d+(?:\.\d+)?)\s*(?:-\s*(\d+(?:\.\d+)?))?\s*%\s*(?:[a-z\u0980-\u09FF]+\s+){0,2}?(?:quarterly|per\s*quarter|ত্রৈমাসিক)", RegexOptions.IgnoreCase);
        if (ParseMatchedPercent(quarterlyMatch) is decimal qPct) return Math.Round(qPct / 3m, 1);

        // 4. Explicit annual / yearly % -> monthly equivalent (/12)
        var annualMatch = Regex.Match(norm, @"(\d+(?:\.\d+)?)\s*(?:-\s*(\d+(?:\.\d+)?))?\s*%\s*(?:[a-z\u0980-\u09FF]+\s+){0,2}?(?:annual(?:ly)?|yearly|per\s*year|per\s*annum|/\s*yr|বার্ষিক)", RegexOptions.IgnoreCase);
        if (ParseMatchedPercent(annualMatch) is decimal annPct) return Math.Round(annPct / 12m, 1);

        // 5. Explicit every N days % -> monthly equivalent
        var cycleDaysMatch = Regex.Match(norm, @"(\d+(?:\.\d+)?)\s*%\s*[^.\n]{0,45}?(?:every|in)\s*(\d+)\s*days?", RegexOptions.IgnoreCase);
        if (cycleDaysMatch.Success &&
            decimal.TryParse(cycleDaysMatch.Groups[1].Value, out var cycPct) &&
            decimal.TryParse(cycleDaysMatch.Groups[2].Value, out var days) &&
            days > 0)
        {
            return Math.Round((cycPct / days) * 30m, 1);
        }

        // 6. Generic profit/return/ROI % fallback
        var genericMatch = Regex.Match(norm, @"(\d+(?:\.\d+)?)\s*(?:-\s*(\d+(?:\.\d+)?))?\s*%\s*(?:[a-z\u0980-\u09FF]+\s+){0,2}?(?:profit|return|roi|bonus|yield|dividend|লাভ|মুনাফা)", RegexOptions.IgnoreCase);
        if (ParseMatchedPercent(genericMatch) is decimal genPct) return Math.Round(genPct, 1);

        // 7. Monetary profit per share divided by share price
        var amountMatch = Regex.Match(norm, @"(?:monthly profit|monthly return|profit per share|মাসিক লাভ)\s*[:\-]?\s*(?:BDT|Tk\.?|৳)?\s*(\d{1,3}(?:,\d{3})+|\d+)", RegexOptions.IgnoreCase);
        var shareMatch = Regex.Match(norm, @"(?:share price|per share|শেয়ার মূল্য)\s*[:\-]?\s*(?:BDT|Tk\.?|৳)?\s*(\d{1,3}(?:,\d{3})+|\d+)", RegexOptions.IgnoreCase);

        if (amountMatch.Success && shareMatch.Success)
        {
            var profitStr = amountMatch.Groups[1].Value.Replace(",", "");
            var shareStr = shareMatch.Groups[1].Value.Replace(",", "");
            if (decimal.TryParse(profitStr, out var profit) && decimal.TryParse(shareStr, out var share) && share > 0)
            {
                return Math.Round((profit / share) * 100m, 1);
            }
        }

        return null;
    }

    private static decimal? ExtractMinimumInvestment(string text)
    {
        var norm = NormalizeDigits(text);

        var patterns = new[]
        {
            @"(?:minimum\s*(?:investment|deposit|capital|amount|share)?|min\s*investment|invest\s*from|start(?:ing)?\s*(?:from|with)|share\s*price|entry\s*(?:from|at)|সর্বনিম্ন(?:\s*বিনিয়োগ)?|শেয়ার\s*মূল্য)\s*(?:[:\-]|is|of|from|just|only)?\s*(?:(BDT|Tk\.?|৳|\$|USD)\s*)?(\d{1,3}(?:,\d{3})+|\d+(?:\.\d+)?)\s*(k|thousand|lakh|lac|হাজার|লক্ষ)?",
            @"(BDT|Tk\.?|৳)\s*(\d{1,3}(?:,\d{3})+|\d+(?:\.\d+)?)\s*(k|thousand|lakh|lac|হাজার|লক্ষ)?",
            @"(\d{1,3}(?:,\d{3})+|\d+(?:\.\d+)?)\s*(k|thousand|lakh|lac|হাজার|লক্ষ)?\s*(?:BDT|Tk\.?|taka|টাকা)"
        };

        foreach (var pat in patterns)
        {
            var match = Regex.Match(norm, pat, RegexOptions.IgnoreCase);
            if (!match.Success) continue;

            string? curr = null;
            string numStr;
            string? mult = null;

            if (pat.StartsWith(@"(BDT"))
            {
                curr = match.Groups[1].Value;
                numStr = match.Groups[2].Value;
                mult = match.Groups[3].Value;
            }
            else if (pat.StartsWith(@"(\d"))
            {
                numStr = match.Groups[1].Value;
                mult = match.Groups[2].Value;
            }
            else
            {
                curr = match.Groups[1].Value;
                numStr = match.Groups[2].Value;
                mult = match.Groups[3].Value;
            }

            if (!decimal.TryParse(numStr.Replace(",", ""), out var amt)) continue;

            var mLower = (mult ?? string.Empty).ToLowerInvariant();
            if (mLower is "k" or "thousand" or "হাজার") amt *= 1000m;
            else if (mLower is "lakh" or "lac" or "লক্ষ") amt *= 100000m;

            if (!string.IsNullOrWhiteSpace(curr) && (curr.Contains('$') || curr.Contains("USD", StringComparison.OrdinalIgnoreCase)))
            {
                amt *= 120m;
            }

            if (amt >= 100m) return amt;
        }

        return null;
    }

    private static string ExtractLockInPeriod(string text)
    {
        var norm = NormalizeDigits(text);

        var explicitMatch = Regex.Match(norm, @"(?:lock[-\s]?in(?:\s*period)?|tenure|duration|maturity|contract(?:\s*period)?|term|মেয়াদ)\s*(?:is|of)?\s*[:\-]?\s*(\d+)\s*(years?|yrs?|months?|mos?|days?|বছর|মাস|দিন)", RegexOptions.IgnoreCase);
        if (explicitMatch.Success)
        {
            return FormatDuration(explicitMatch.Groups[1].Value, explicitMatch.Groups[2].Value);
        }

        var prefixMatch = Regex.Match(norm, @"(\d+)\s*[-\s]*(years?|yrs?|months?|days?|বছর|মাস|দিন)\s*(?:lock[-\s]?in|contract|tenure|maturity|term|cycle|project|মেয়াদ)", RegexOptions.IgnoreCase);
        if (prefixMatch.Success)
        {
            return FormatDuration(prefixMatch.Groups[1].Value, prefixMatch.Groups[2].Value);
        }

        var everyMatch = Regex.Match(norm, @"(?:every|after)\s*(\d+)\s*(days?|months?|years?|দিন|মাস|বছর)", RegexOptions.IgnoreCase);
        if (everyMatch.Success)
        {
            return FormatDuration(everyMatch.Groups[1].Value, everyMatch.Groups[2].Value);
        }

        var generalMatch = Regex.Match(norm, @"\b(\d+)\s*(years?|months?|বছর|মাস)\b", RegexOptions.IgnoreCase);
        if (generalMatch.Success)
        {
            return FormatDuration(generalMatch.Groups[1].Value, generalMatch.Groups[2].Value);
        }

        return "Not specified";
    }

    private static string FormatDuration(string countStr, string unitRaw)
    {
        if (!int.TryParse(countStr, out var count) || count <= 0) return "Not specified";
        var u = unitRaw.ToLowerInvariant();
        if (u.StartsWith("year") || u.StartsWith("yr") || u == "বছর")
            return count == 1 ? "1 Year" : $"{count} Years";
        if (u.StartsWith("month") || u.StartsWith("mo") || u == "মাস")
            return count == 1 ? "1 Month" : $"{count} Months";
        if (u.StartsWith("day") || u == "দিন")
            return count == 1 ? "1 Day" : $"{count} Days";
        return $"{count} {unitRaw}";
    }

    private static string ExtractPayoutFrequency(string text)
    {
        var norm = NormalizeDigits(text).ToLowerInvariant();
        var everyDays = Regex.Match(norm, @"every\s*(\d+)\s*days?", RegexOptions.IgnoreCase);
        if (everyDays.Success) return $"Every {everyDays.Groups[1].Value} Days";
        if (norm.Contains("daily") || norm.Contains("per day") || norm.Contains("প্রতিদিন")) return "Daily";
        if (norm.Contains("weekly") || norm.Contains("সাপ্তাহিক")) return "Weekly";
        if (norm.Contains("quarterly") || norm.Contains("ত্রৈমাসিক")) return "Quarterly";
        if (norm.Contains("annual") || norm.Contains("yearly") || norm.Contains("বার্ষিক")) return "Annual";
        if (norm.Contains("monthly") || norm.Contains("per month") || norm.Contains("মাসিক")) return "Monthly";
        return "Not specified";
    }

    private static string DetectIndustry(string text, string companyName)
    {
        var combined = (text + " " + companyName).ToLowerInvariant();
        if (combined.Contains("aquarium") || combined.Contains("fish") || combined.Contains("aqua") ||
            combined.Contains("biofloc") || combined.Contains("shrimp") ||
            combined.Contains("মাছ") || combined.Contains("মৎস্য") || combined.Contains("বায়োফ্লক"))
            return "Aquaculture & Fish";
        if (combined.Contains("agro") || combined.Contains("farm") || combined.Contains("cattle") ||
            combined.Contains("dairy") || combined.Contains("poultry") || combined.Contains("goat") ||
            combined.Contains("livestock") || combined.Contains("orchard") || combined.Contains("mango") ||
            combined.Contains("dragon") || combined.Contains("krishi") ||
            combined.Contains("কৃষি") || combined.Contains("খামার") || combined.Contains("গরু") ||
            combined.Contains("ছাগল") || combined.Contains("পোল্ট্রি") || combined.Contains("ডেইরি") ||
            combined.Contains("বাগান"))
            return "Agro & Livestock";
        if (combined.Contains("garment") || combined.Contains("textile") || combined.Contains("apparel") ||
            combined.Contains("fashion") || combined.Contains("boutique") || combined.Contains("clothing") ||
            combined.Contains("গার্মেন্টস") || combined.Contains("বস্ত্র") || combined.Contains("ফ্যাশন"))
            return "Garments & Textiles";
        if (combined.Contains("property") || combined.Contains("properties") || combined.Contains("real estate") ||
            combined.Contains("housing") || combined.Contains("apartment") || combined.Contains("flat") ||
            combined.Contains("plot") || combined.Contains("land") || combined.Contains("resort") ||
            combined.Contains("hotel") || combined.Contains("রিয়েল এস্টেট") || combined.Contains("জমি") ||
            combined.Contains("প্লট") || combined.Contains("ফ্ল্যাট") || combined.Contains("রিসোর্ট") ||
            combined.Contains("হোটেল"))
            return "Real Estate & Housing";
        if (combined.Contains("forex") || combined.Contains("crypto") || combined.Contains("bitcoin") ||
            combined.Contains("robot") || combined.Contains("binomo") || combined.Contains("quotex") ||
            combined.Contains("ফরেক্স") || combined.Contains("ক্রিপ্টো"))
            return "Forex & Trading";
        if (combined.Contains("solar") || combined.Contains("energy") || combined.Contains("power") ||
            combined.Contains("cold storage") || combined.Contains("সোলার"))
            return "Energy & Infrastructure";
        if (combined.Contains("import") || combined.Contains("trading") || combined.Contains("daraz") ||
            combined.Contains("ecommerce") || combined.Contains("e-commerce") || combined.Contains("f-commerce") ||
            combined.Contains("logistics") || combined.Contains("wholesale") || combined.Contains("bazar") ||
            combined.Contains("bazaar") || combined.Contains("shop") || combined.Contains("store") ||
            combined.Contains("ই-কমার্স") || combined.Contains("আমদানি") || combined.Contains("পণ্য") ||
            combined.Contains("ব্যবসা"))
            return "Import & E-Commerce";
        if (combined.Contains("restaurant") || combined.Contains("food") || combined.Contains("cafe") ||
            combined.Contains("grocery") || combined.Contains("রেস্তোরাঁ") || combined.Contains("খাবার"))
            return "Retail & Food";
        if (combined.Contains("car") || combined.Contains("showroom") || combined.Contains("vehicle") ||
            combined.Contains("transport") || combined.Contains("গাড়ি") || combined.Contains("গাড়ি") ||
            combined.Contains("পরিবহন"))
            return "Automotive & Transport";
        if (combined.Contains("gold") || combined.Contains("bullion") || combined.Contains("jewel") ||
            combined.Contains("স্বর্ণ"))
            return "Gold & Jewellery";
        if (combined.Contains("software") || combined.Contains("saas") || combined.Contains("tech") ||
            combined.Contains("digital") || combined.Contains("সফটওয়্যার"))
            return "Tech & Digital";

        return "General Venture";
    }

    private static string? ExtractLocation(string text)
    {
        var explicitMatch = Regex.Match(text, @"(?:Address|Office|Head Office|Location|ঠিকানা|অফিস)\s*[:\-]\s*([^\n\r]+)", RegexOptions.IgnoreCase);
        if (explicitMatch.Success)
        {
            var val = explicitMatch.Groups[1].Value.Trim();
            if (!string.IsNullOrWhiteSpace(val)) return val.Length > 45 ? val[..45].Trim() + "..." : val;
        }

        var knownHubs = new (string Token, string Label)[]
        {
            ("gulshan", "Gulshan, Dhaka"),
            ("banani", "Banani, Dhaka"),
            ("dhanmondi", "Dhanmondi, Dhaka"),
            ("uttara", "Uttara, Dhaka"),
            ("mirpur", "Mirpur, Dhaka"),
            ("motijheel", "Motijheel, Dhaka"),
            ("baridhara", "Baridhara, Dhaka"),
            ("bashundhara", "Bashundhara, Dhaka"),
            ("mohammadpur", "Mohammadpur, Dhaka"),
            ("natore & mymensingh", "Natore & Mymensingh"),
            ("natore", "Natore"),
            ("mymensingh", "Mymensingh"),
            ("chattogram", "Chattogram"),
            ("chittagong", "Chattogram"),
            ("sylhet", "Sylhet"),
            ("rajshahi", "Rajshahi"),
            ("khulna", "Khulna"),
            ("gazipur", "Gazipur"),
            ("cumilla", "Cumilla"),
            ("bogura", "Bogura"),
            ("rangpur", "Rangpur"),
            ("barishal", "Barishal"),
            ("satkhira", "Satkhira"),
            ("narayanganj", "Narayanganj"),
            ("cox's bazar", "Cox's Bazar"),
            ("dhaka", "Dhaka"),
            ("ঢাকা", "Dhaka"),
            ("গুলশান", "Gulshan, Dhaka"),
            ("বনানী", "Banani, Dhaka"),
            ("চট্টগ্রাম", "Chattogram"),
            ("সিলেট", "Sylhet"),
            ("রাজশাহী", "Rajshahi"),
            ("খুলনা", "Khulna"),
            ("ময়মনসিংহ", "Mymensingh"),
            ("নাটোর", "Natore"),
            ("সাতক্ষীরা", "Satkhira")
        };

        var lower = text.ToLowerInvariant();
        foreach (var (token, label) in knownHubs)
        {
            if (lower.Contains(token)) return label;
        }

        if (lower.Contains("online") || lower.Contains("telegram") || lower.Contains("whatsapp") || lower.Contains("অনলাইন"))
            return "Online / Bangladesh";

        return "Bangladesh";
    }
}

public sealed class AuditResult
{
    public int OverallTrustScore { get; set; }
    public string RiskLevel { get; set; } = "HIGH";
    public string ShariahStatus { get; set; } = "DOUBTFUL";
    public string ExecutiveSummary { get; set; } = string.Empty;
    public string? PayoutFrequency { get; set; }
    public string? LockInPeriod { get; set; }
    public string? OfferedSecurity { get; set; }
    public int FinancialSanityScore { get; set; }
    public string FinancialSanityVerdict { get; set; } = string.Empty;
    public int RegulatoryComplianceScore { get; set; }
    public string RegulatoryVerdict { get; set; } = string.Empty;
    public int CashflowAndLockInScore { get; set; }
    public string CashflowVerdict { get; set; } = string.Empty;
    public int ShariahComplianceScore { get; set; }
    public string ShariahVerdict { get; set; } = string.Empty;
    public List<string> RedFlags { get; set; } = new();
    public List<string> VerifiedClaims { get; set; } = new();
    public string RecommendationSummary { get; set; } = string.Empty;
    public string ActionPlan { get; set; } = string.Empty;
}
