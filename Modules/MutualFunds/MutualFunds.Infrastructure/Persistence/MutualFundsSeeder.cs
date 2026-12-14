using Microsoft.EntityFrameworkCore;
using MutualFunds.Domain;

namespace MutualFunds.Infrastructure.Persistence;

public static class MutualFundsSeeder
{
    public static async Task SeedAsync(DbContext db)
    {
        if (db is not MutualFundsDbContext mfDb) return;

        var existingAmcs = await mfDb.Amcs.ToListAsync();
        var amcMap = existingAmcs.ToDictionary(a => a.Name, a => a.Id, StringComparer.OrdinalIgnoreCase);

        var seedAmcs = new[]
        {
            "Shanta Asset Management Ltd",
            "IDLC Asset Management Ltd",
            "VIPB Asset Management Company",
            "EDGE AMC Limited",
            "LR Global Bangladesh AMC"
        };

        var newAmcs = new List<AMC>();
        foreach (var name in seedAmcs)
        {
            if (!amcMap.ContainsKey(name))
            {
                var id = Guid.NewGuid();
                amcMap[name] = id;
                newAmcs.Add(new AMC { Id = id, Name = name });
            }
        }
        if (newAmcs.Count > 0)
            await mfDb.Amcs.AddRangeAsync(newAmcs);

        var existingFundNames = (await mfDb.MutualFunds.Select(f => f.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedFunds = new List<MutualFund>
        {
            new()
            {
                Id = Guid.NewGuid(),
                AmcId = amcMap["Shanta Asset Management Ltd"],
                AmcName = "Shanta Asset Management Ltd",
                Category = "FIXED_INCOME",
                Name = "Shanta First Income Unit Fund",
                Nav = 11.24m,
                ReturnRate1Y = 10.85m,
                ReturnRate3Y = 9.80m,
                ReturnRate5Y = 9.45m,
                MinInvestment = 5000m,
                ExpenseRatio = 1.15m,
                FundSize = "150 Crore BDT",
                RiskLevel = "LOW",
                Features = new() { "Quarterly cash dividend distribution", "Backed by Government Treasury & Sukuk", "Low NAV volatility" },
                Objective = "Preserve capital while delivering predictable cash returns higher than typical bank savings accounts."
            },
            new()
            {
                Id = Guid.NewGuid(),
                AmcId = amcMap["IDLC Asset Management Ltd"],
                AmcName = "IDLC Asset Management Ltd",
                Category = "BALANCED",
                Name = "IDLC Balanced Fund",
                Nav = 12.85m,
                ReturnRate1Y = 14.50m,
                ReturnRate3Y = 12.20m,
                ReturnRate5Y = 11.60m,
                MinInvestment = 5000m,
                ExpenseRatio = 1.50m,
                FundSize = "220 Crore BDT",
                RiskLevel = "MODERATE",
                Features = new() { "Balanced 60:40 Equity to Fixed-income ratio", "SIP enabled for monthly auto-invest", "Tax rebate eligible" },
                Objective = "Achieve medium-to-long term capital appreciation with steady dividend income through diversified asset allocation."
            },
            new()
            {
                Id = Guid.NewGuid(),
                AmcId = amcMap["VIPB Asset Management Company"],
                AmcName = "VIPB Asset Management Company",
                Category = "GROWTH",
                Name = "VIPB Growth Fund",
                Nav = 14.10m,
                ReturnRate1Y = 18.20m,
                ReturnRate3Y = 15.40m,
                ReturnRate5Y = 14.10m,
                MinInvestment = 10000m,
                ExpenseRatio = 1.85m,
                FundSize = "180 Crore BDT",
                RiskLevel = "HIGH",
                Features = new() { "Deep value equity research", "Focus on high-growth market leaders", "BSEC approved open-ended scheme" },
                Objective = "Maximize alpha and long-term capital compounding by investing strictly in high-governance undervalued listed companies."
            },
            new()
            {
                Id = Guid.NewGuid(),
                AmcId = amcMap["EDGE AMC Limited"],
                AmcName = "EDGE AMC Limited",
                Category = "GROWTH",
                Name = "EDGE Bangladesh Mutual Fund",
                Nav = 13.40m,
                ReturnRate1Y = 16.40m,
                ReturnRate3Y = 13.90m,
                ReturnRate5Y = 12.75m,
                MinInvestment = 5000m,
                ExpenseRatio = 1.65m,
                FundSize = "110 Crore BDT",
                RiskLevel = "MODERATE",
                Features = new() { "Fundamental research-driven portfolio", "Weekly NAV transparency", "SIP & tax rebate eligible" },
                Objective = "Outperform DSEX over the medium-to-long term via disciplined bottom-up equity selection."
            },
            new()
            {
                Id = Guid.NewGuid(),
                AmcId = amcMap["Shanta Asset Management Ltd"],
                AmcName = "Shanta Asset Management Ltd",
                Category = "BALANCED",
                Name = "Shanta Amanah Shariah Fund",
                Nav = 11.95m,
                ReturnRate1Y = 13.10m,
                ReturnRate3Y = 11.40m,
                ReturnRate5Y = 10.80m,
                MinInvestment = 5000m,
                ExpenseRatio = 1.40m,
                FundSize = "135 Crore BDT",
                RiskLevel = "MODERATE",
                Features = new() { "100% Shariah-compliant equities & Sukuk", "Annual Shariah purification audit", "Tax rebate eligible" },
                Objective = "Generate ethical capital growth and dividend yield adhering strictly to Islamic Shariah guidelines."
            }
        };

        var newFunds = seedFunds.Where(f => !existingFundNames.Contains(f.Name)).ToList();
        if (newFunds.Count > 0)
            await mfDb.MutualFunds.AddRangeAsync(newFunds);

        var existingProfileNames = (await mfDb.AmcProfiles.Select(p => p.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedProfiles = new List<AMCProfile>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Shanta Asset Management Ltd",
                Established = 2015,
                PaidUpCapital = "30 Crore BDT",
                Aum = "540 Crore BDT",
                TotalFunds = 4,
                Chairman = "Khondoker Monir Uddin",
                Md = "Mohammad Emran Hasan",
                Headquarters = "Gulshan Avenue, Dhaka",
                Rating = "AA+",
                RatingAgency = "CRISL",
                RiskLevel = "LOW",
                ParentOrg = "Shanta Holdings Ltd",
                FundTypes = new() { "Fixed Income", "Shariah Balanced", "Growth Equity" },
                InvestmentPhilosophy = "Disciplined risk-adjusted returns backed by institutional fixed-income and blue-chip equities.",
                Website = "https://www.shanta-aml.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "IDLC Asset Management Ltd",
                Established = 2015,
                PaidUpCapital = "25 Crore BDT",
                Aum = "680 Crore BDT",
                TotalFunds = 5,
                Chairman = "M. Jamal Uddin",
                Md = "Rajib Kumar Dey",
                Headquarters = "Gulshan-1, Dhaka",
                Rating = "AAA",
                RatingAgency = "CRAB",
                RiskLevel = "LOW",
                ParentOrg = "IDLC Finance PLC",
                FundTypes = new() { "Balanced", "Growth", "SIP Income" },
                InvestmentPhilosophy = "Research-led long-term compounding with automated monthly SIP wealth plans.",
                Website = "https://aml.idlc.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "VIPB Asset Management Company",
                Established = 2008,
                PaidUpCapital = "35 Crore BDT",
                Aum = "820 Crore BDT",
                TotalFunds = 6,
                Chairman = "Ziauddin Ahmed",
                Md = "Shahidul Islam",
                Headquarters = "Banani, Dhaka",
                Rating = "AA+",
                RatingAgency = "CRAB",
                RiskLevel = "MODERATE",
                ParentOrg = "VIPB Group",
                FundTypes = new() { "Growth", "Closed-End", "Fixed Income" },
                InvestmentPhilosophy = "Concentrated high-conviction value investing in top-governed listed enterprises.",
                Website = "https://www.vipbamc.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "EDGE AMC Limited",
                Established = 2018,
                PaidUpCapital = "15 Crore BDT",
                Aum = "310 Crore BDT",
                TotalFunds = 4,
                Chairman = "Asif Khan",
                Md = "Ali Imam",
                Headquarters = "Gulshan-2, Dhaka",
                Rating = "AA",
                RatingAgency = "NCR",
                RiskLevel = "MODERATE",
                ParentOrg = "EDGE Research & Consulting",
                FundTypes = new() { "Growth Equity", "Al-Amin Shariah", "High-Yield Fixed" },
                InvestmentPhilosophy = "Bottom-up intrinsic valuation with strict governance and cashflow screening.",
                Website = "https://www.edgeamc.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "LR Global Bangladesh AMC",
                Established = 2008,
                PaidUpCapital = "20 Crore BDT",
                Aum = "950 Crore BDT",
                TotalFunds = 6,
                Chairman = "Reaz Islam",
                Md = "Reaz Islam",
                Headquarters = "Gulshan-1, Dhaka",
                Rating = "AA",
                RatingAgency = "CRISL",
                RiskLevel = "MODERATE",
                ParentOrg = "LR Managers",
                FundTypes = new() { "Closed-End", "Open-End Balanced" },
                InvestmentPhilosophy = "Multi-sector capital appreciation across listed equities and money-market instruments.",
                Website = "https://www.lrglobalbd.com"
            }
        };

        var newProfiles = seedProfiles.Where(p => !existingProfileNames.Contains(p.Name)).ToList();
        if (newProfiles.Count > 0)
            await mfDb.AmcProfiles.AddRangeAsync(newProfiles);

        await mfDb.SaveChangesAsync();
    }
}
