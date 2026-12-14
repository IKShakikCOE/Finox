using Insurance.Domain;
using Microsoft.EntityFrameworkCore;

namespace Insurance.Infrastructure.Persistence;

public static class InsuranceSeeder
{
    public static async Task SeedAsync(DbContext db)
    {
        if (db is not InsuranceDbContext insDb) return;

        var existingCompanies = await insDb.Companies.ToListAsync();
        var companyMap = existingCompanies.ToDictionary(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase);

        var seedCompanies = new[]
        {
            "MetLife Bangladesh",
            "Green Delta Insurance PLC",
            "Guardian Life Insurance Ltd",
            "Pragati Life Insurance PLC",
            "Delta Life Insurance Co. Ltd"
        };

        var newCompanies = new List<InsuranceCompany>();
        foreach (var name in seedCompanies)
        {
            if (!companyMap.ContainsKey(name))
            {
                var id = Guid.NewGuid();
                companyMap[name] = id;
                newCompanies.Add(new InsuranceCompany { Id = id, Name = name });
            }
        }
        if (newCompanies.Count > 0)
            await insDb.Companies.AddRangeAsync(newCompanies);

        var existingProductNames = (await insDb.InsuranceProducts.Select(p => p.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedProducts = new List<InsuranceProduct>
        {
            new()
            {
                Id = Guid.NewGuid(),
                CompanyId = companyMap["MetLife Bangladesh"],
                CompanyName = "MetLife Bangladesh",
                Category = "LIFE",
                Name = "MetLife Three Payment Plan (3PP)",
                PremiumRange = "BDT 2,500 - 25,000 / mo",
                CoverageAmount = "BDT 500,000 - 10,000,000",
                Tenure = "12 - 21 Years",
                MaturityBenefit = "25% payout at 1/3 & 2/3 term, 50% + bonus at maturity",
                Features = new() { "Periodic cashbacks before maturity", "Full sum assured life cover", "Income tax rebate eligible" },
                Eligibility = "Bangladeshi residents aged 18 - 55"
            },
            new()
            {
                Id = Guid.NewGuid(),
                CompanyId = companyMap["Green Delta Insurance PLC"],
                CompanyName = "Green Delta Insurance PLC",
                Category = "HEALTH",
                Name = "Green Delta Shastho Sheba Health Plan",
                PremiumRange = "BDT 4,500 - 18,000 / yr",
                CoverageAmount = "BDT 100,000 - 1,000,000",
                Tenure = "1 Year (Renewable)",
                MaturityBenefit = "Cashless hospitalization & diagnostic cover",
                Features = new() { "150+ partner hospitals nationwide", "IPD, OPD & maternity coverage", "24/7 digital claim support" },
                Eligibility = "Individuals and families aged 1 - 65"
            },
            new()
            {
                Id = Guid.NewGuid(),
                CompanyId = companyMap["Guardian Life Insurance Ltd"],
                CompanyName = "Guardian Life Insurance Ltd",
                Category = "CHILD",
                Name = "Guardian Shwapno Child Education Plan",
                PremiumRange = "BDT 2,000 - 15,000 / mo",
                CoverageAmount = "BDT 300,000 - 5,000,000",
                Tenure = "10 - 20 Years",
                MaturityBenefit = "Guaranteed education fund + waiver of future premiums",
                Features = new() { "Premium waiver if parent passes away", "Annual scholarship payout", "Tax rebate under NBR rules" },
                Eligibility = "Parents aged 20 - 50"
            },
            new()
            {
                Id = Guid.NewGuid(),
                CompanyId = companyMap["Pragati Life Insurance PLC"],
                CompanyName = "Pragati Life Insurance PLC",
                Category = "PENSION",
                Name = "Pragati Smart Retirement Pension Plan",
                PremiumRange = "BDT 3,000 - 30,000 / mo",
                CoverageAmount = "BDT 500,000 - 8,000,000",
                Tenure = "10 - 25 Years",
                MaturityBenefit = "Monthly lifetime annuity or lump-sum payout",
                Features = new() { "Inflation-adjusted bonus additions", "Critical illness rider option", "NBR tax rebate eligible" },
                Eligibility = "Salaried & self-employed aged 21 - 55"
            },
            new()
            {
                Id = Guid.NewGuid(),
                CompanyId = companyMap["Delta Life Insurance Co. Ltd"],
                CompanyName = "Delta Life Insurance Co. Ltd",
                Category = "LIFE",
                Name = "Delta Takaful Islamic Endowment Plan",
                PremiumRange = "BDT 2,000 - 20,000 / mo",
                CoverageAmount = "BDT 400,000 - 6,000,000",
                Tenure = "10 - 20 Years",
                MaturityBenefit = "Sum assured + Shariah-compliant Mudarabah profit",
                Features = new() { "100% Shariah supervised fund", "Accidental death double benefit", "Policy loan facility after 2 years" },
                Eligibility = "Individuals aged 18 - 55"
            }
        };

        var newProducts = seedProducts.Where(p => !existingProductNames.Contains(p.Name)).ToList();
        if (newProducts.Count > 0)
            await insDb.InsuranceProducts.AddRangeAsync(newProducts);

        var existingProfileNames = (await insDb.InsuranceProfiles.Select(p => p.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedProfiles = new List<InsuranceProfile>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "MetLife Bangladesh",
                Type = "Foreign Life Insurer",
                Established = 1952,
                PaidUpCapital = "N/A (Branch Operation)",
                TotalAssets = "19,500 Crore BDT",
                ClaimSettlementRatio = 97.8m,
                Branches = 220,
                Employees = 1200,
                Agents = 16000,
                Chairman = "Regional Leadership",
                Md = "Ala Ahmad",
                Headquarters = "Motijheel C/A, Dhaka",
                Rating = "AAA",
                RatingAgency = "CRAB",
                RiskLevel = "LOW",
                SolvencyRatio = 2.45m,
                Products = new() { "Three Payment Plan", "Education Protection", "Hospital Care" },
                Website = "https://www.metlife.com.bd"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Green Delta Insurance PLC",
                Type = "General / Non-Life Insurer",
                Established = 1985,
                PaidUpCapital = "100.19 Crore BDT",
                TotalAssets = "1,420 Crore BDT",
                ClaimSettlementRatio = 95.4m,
                Branches = 42,
                Employees = 780,
                Agents = 1200,
                Chairman = "A.Q.M. Nurul Absar",
                Md = "Farzanah Chowdhury",
                Headquarters = "Mohakhali C/A, Dhaka",
                Rating = "AAA",
                RatingAgency = "CRISL",
                RiskLevel = "LOW",
                SolvencyRatio = 2.15m,
                Products = new() { "Health Insurance", "Motor Insurance", "Fire & Marine" },
                Website = "https://green-delta.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Guardian Life Insurance Ltd",
                Type = "Private Life Insurer",
                Established = 2013,
                PaidUpCapital = "32.40 Crore BDT",
                TotalAssets = "780 Crore BDT",
                ClaimSettlementRatio = 96.5m,
                Branches = 65,
                Employees = 620,
                Agents = 5400,
                Chairman = "Tapan Chowdhury",
                Md = "Sheikh Rakibul Karim",
                Headquarters = "Gulshan-1, Dhaka",
                Rating = "AA+",
                RatingAgency = "CRAB",
                RiskLevel = "LOW",
                SolvencyRatio = 1.92m,
                Products = new() { "EasyLife Digital", "Child Education Plan", "Group Health" },
                Website = "https://www.guardianlife.com.bd"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Pragati Life Insurance PLC",
                Type = "Private Life Insurer",
                Established = 2000,
                PaidUpCapital = "32.51 Crore BDT",
                TotalAssets = "910 Crore BDT",
                ClaimSettlementRatio = 94.1m,
                Branches = 95,
                Employees = 540,
                Agents = 8500,
                Chairman = "Khalilur Rahman",
                Md = "Md. Jalalul Azim",
                Headquarters = "Kawran Bazar, Dhaka",
                Rating = "AA",
                RatingAgency = "NCR",
                RiskLevel = "LOW",
                SolvencyRatio = 1.75m,
                Products = new() { "Smart Retirement Plan", "Endowment Plan", "Takaful Cover" },
                Website = "https://pragatilife.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Delta Life Insurance Co. Ltd",
                Type = "Private Life Insurer",
                Established = 1986,
                PaidUpCapital = "123.75 Crore BDT",
                TotalAssets = "4,850 Crore BDT",
                ClaimSettlementRatio = 93.2m,
                Branches = 180,
                Employees = 1450,
                Agents = 24000,
                Chairman = "Hafiz Ahmed Mazumder",
                Md = "Uttam Kumar Sadhu",
                Headquarters = "Gulshan-2, Dhaka",
                Rating = "AA+",
                RatingAgency = "CRISL",
                RiskLevel = "LOW",
                SolvencyRatio = 1.88m,
                Products = new() { "Islamic Takaful", "Gono-Grameen Bima", "Money-Back Plan" },
                Website = "https://www.deltalife.org"
            }
        };

        var newProfiles = seedProfiles.Where(p => !existingProfileNames.Contains(p.Name)).ToList();
        if (newProfiles.Count > 0)
            await insDb.InsuranceProfiles.AddRangeAsync(newProfiles);

        await insDb.SaveChangesAsync();
    }
}
