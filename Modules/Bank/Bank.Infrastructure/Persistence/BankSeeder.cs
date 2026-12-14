using Bank.Domain;
using Microsoft.EntityFrameworkCore;

namespace Bank.Infrastructure.Persistence;

public static class BankSeeder
{
    public static async Task SeedAsync(DbContext db)
    {
        if (db is not BankDbContext bankDb) return;

        var existingBanks = await bankDb.Banks.ToListAsync();
        var bankMap = existingBanks.ToDictionary(b => b.Name, b => b.Id, StringComparer.OrdinalIgnoreCase);

        var seedBanks = new (string Name, string Logo)[]
        {
            ("BRAC Bank PLC", "brac_bank.png"),
            ("The City Bank PLC", "city_bank.png"),
            ("Eastern Bank PLC (EBL)", "ebl.png"),
            ("Dutch-Bangla Bank PLC (DBBL)", "dbbl.png"),
            ("Islami Bank Bangladesh PLC", "ibbl.png")
        };

        var newBanks = new List<BankEntity>();
        foreach (var (name, logo) in seedBanks)
        {
            if (!bankMap.ContainsKey(name))
            {
                var id = Guid.NewGuid();
                bankMap[name] = id;
                newBanks.Add(new BankEntity { Id = id, Name = name, Logo = logo });
            }
        }
        if (newBanks.Count > 0)
            await bankDb.Banks.AddRangeAsync(newBanks);

        var existingProductNames = (await bankDb.BankProducts.Select(p => p.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedProducts = new List<BankProduct>
        {
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["BRAC Bank PLC"],
                BankName = "BRAC Bank PLC",
                Category = "DPS",
                Name = "BRAC Bank Prothom DPS",
                InterestRate = 8.50m,
                MinDeposit = 1000m,
                Tenure = "1 - 5 Years",
                Features = new() { "Automatic monthly debit", "Life insurance coverage", "Flexible monthly installments" },
                Eligibility = "Any Bangladeshi citizen aged 18+"
            },
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["BRAC Bank PLC"],
                BankName = "BRAC Bank PLC",
                Category = "FDR",
                Name = "BRAC Bank Term Deposit",
                InterestRate = 9.00m,
                MinDeposit = 50000m,
                Tenure = "3 Months - 3 Years",
                Features = new() { "Up to 90% loan against deposit", "Interest payout monthly/quarterly", "Automatic renewal" },
                Eligibility = "Individuals and institutions"
            },
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["The City Bank PLC"],
                BankName = "The City Bank PLC",
                Category = "DPS",
                Name = "City Islamic Monthly Mudaraba DPS",
                InterestRate = 8.75m,
                MinDeposit = 2000m,
                Tenure = "3 - 5 Years",
                Features = new() { "100% Shariah compliant", "Quarterly profit distribution", "Free internet banking" },
                Eligibility = "Individuals seeking halal returns"
            },
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["The City Bank PLC"],
                BankName = "The City Bank PLC",
                Category = "FDR",
                Name = "City Max High-Yield Fixed Deposit",
                InterestRate = 9.25m,
                MinDeposit = 100000m,
                Tenure = "1 Year",
                Features = new() { "Highest tier market yield", "Instant digital issuance via Citytouch", "Overdraft facility" },
                Eligibility = "High net-worth & retail savers"
            },
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["Eastern Bank PLC (EBL)"],
                BankName = "Eastern Bank PLC (EBL)",
                Category = "SAVINGS",
                Name = "EBL Classic High-Interest Savings",
                InterestRate = 4.50m,
                MinDeposit = 5000m,
                Tenure = "Ongoing",
                Features = new() { "Dual currency Visa/Mastercard debit", "Unlimited digital fund transfers (NPSB/BEFTN)", "SMS banking" },
                Eligibility = "Valid NID & source of fund documents"
            },
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["Dutch-Bangla Bank PLC (DBBL)"],
                BankName = "Dutch-Bangla Bank PLC (DBBL)",
                Category = "FDR",
                Name = "DBBL Prime Fixed Deposit",
                InterestRate = 9.10m,
                MinDeposit = 25000m,
                Tenure = "6 Months - 3 Years",
                Features = new() { "Nationwide ATM & NexusPay integration", "Auto-renewal option", "90% overdraft facility" },
                Eligibility = "Any Bangladeshi resident aged 18+"
            },
            new()
            {
                Id = Guid.NewGuid(),
                BankId = bankMap["Islami Bank Bangladesh PLC"],
                BankName = "Islami Bank Bangladesh PLC",
                Category = "DPS",
                Name = "IBBL Mudaraba Hajj & Special Savings",
                InterestRate = 8.60m,
                MinDeposit = 1000m,
                Tenure = "3 - 10 Years",
                Features = new() { "100% Shariah compliant Mudaraba", "CellFin app deposits", "Zero hidden maintenance fees" },
                Eligibility = "Individuals aged 18+"
            }
        };

        var newProducts = seedProducts.Where(p => !existingProductNames.Contains(p.Name)).ToList();
        if (newProducts.Count > 0)
            await bankDb.BankProducts.AddRangeAsync(newProducts);

        var existingProfileNames = (await bankDb.BankProfiles.Select(p => p.Name).ToListAsync())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var seedProfiles = new List<BankProfile>
        {
            new()
            {
                Id = Guid.NewGuid(),
                Name = "BRAC Bank PLC",
                Type = "Private Commercial Bank",
                Established = 2001,
                AuthorizedCapital = "2,000 Crore BDT",
                PaidUpCapital = "1,769 Crore BDT",
                TotalAssets = "92,500 Crore BDT",
                Branches = 187,
                AtmBooths = 330,
                Employees = 8400,
                Chairman = "Meheriar M. Hasan",
                Md = "Selim R. F. Hussain",
                Headquarters = "Gulshan-1, Dhaka",
                SwiftCode = "BRAKBDDH",
                Rating = "AAA",
                RatingAgency = "CRAB",
                RiskLevel = "LOW",
                NplRatio = 3.1m,
                Services = new() { "SME Banking", "Retail Banking", "Corporate & Treasury" },
                DigitalServices = new() { "Astha App", "Internet Banking", "QR Payments" },
                Website = "https://www.bracbank.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "The City Bank PLC",
                Type = "Private Commercial Bank",
                Established = 1983,
                AuthorizedCapital = "1,500 Crore BDT",
                PaidUpCapital = "1,347 Crore BDT",
                TotalAssets = "58,200 Crore BDT",
                Branches = 134,
                AtmBooths = 410,
                Employees = 5100,
                Chairman = "Aziz Al Kaiser",
                Md = "Mashrur Arefin",
                Headquarters = "Gulshan Avenue, Dhaka",
                SwiftCode = "CIBLBDDH",
                Rating = "AA+",
                RatingAgency = "CRAB",
                RiskLevel = "LOW",
                NplRatio = 3.4m,
                Services = new() { "American Express Cards", "Citygem Priority", "Islamic Banking" },
                DigitalServices = new() { "Citytouch App", "Instant Digital FDR", "BEFTN/NPSB" },
                Website = "https://www.citybankplc.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Eastern Bank PLC (EBL)",
                Type = "Private Commercial Bank",
                Established = 1992,
                AuthorizedCapital = "1,500 Crore BDT",
                PaidUpCapital = "1,357 Crore BDT",
                TotalAssets = "54,800 Crore BDT",
                Branches = 86,
                AtmBooths = 235,
                Employees = 3200,
                Chairman = "Md. Showkat Ali Chowdhury",
                Md = "Ali Reza Iftekhar",
                Headquarters = "Gulshan Avenue, Dhaka",
                SwiftCode = "EBLDBDDH",
                Rating = "AAA",
                RatingAgency = "CRISL",
                RiskLevel = "LOW",
                NplRatio = 2.9m,
                Services = new() { "Retail Banking", "Dual Currency Cards", "Corporate Trade" },
                DigitalServices = new() { "EBL Skybanking", "EBL Insta", "Zero-Fee Digital Transfers" },
                Website = "https://www.ebl.com.bd"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Dutch-Bangla Bank PLC (DBBL)",
                Type = "Private Commercial Bank",
                Established = 1995,
                AuthorizedCapital = "1,500 Crore BDT",
                PaidUpCapital = "878 Crore BDT",
                TotalAssets = "64,900 Crore BDT",
                Branches = 242,
                AtmBooths = 4850,
                Employees = 11200,
                Chairman = "Sayem Ahmed",
                Md = "Abul Kashem Md. Shirin",
                Headquarters = "Motijheel C/A, Dhaka",
                SwiftCode = "DBBLBDDH",
                Rating = "AAA",
                RatingAgency = "CRAB",
                RiskLevel = "LOW",
                NplRatio = 3.8m,
                Services = new() { "Nationwide ATM Network", "Rocket MFS", "Agent Banking" },
                DigitalServices = new() { "NexusPay", "Rocket Wallet", "Internet Banking" },
                Website = "https://www.dutchbanglabank.com"
            },
            new()
            {
                Id = Guid.NewGuid(),
                Name = "Islami Bank Bangladesh PLC",
                Type = "Shariah-Based Islami Bank",
                Established = 1983,
                AuthorizedCapital = "2,000 Crore BDT",
                PaidUpCapital = "1,609 Crore BDT",
                TotalAssets = "198,000 Crore BDT",
                Branches = 395,
                AtmBooths = 2600,
                Employees = 20500,
                Chairman = "Obayed Ullah Al Masud",
                Md = "Mohammed Monirul Moula",
                Headquarters = "Dilkusha C/A, Dhaka",
                SwiftCode = "IBBLBDDH",
                Rating = "AA+",
                RatingAgency = "CRISL",
                RiskLevel = "MODERATE",
                NplRatio = 4.9m,
                Services = new() { "Mudaraba Savings", "Hajj & Waqf Deposits", "Remittance Services" },
                DigitalServices = new() { "CellFin App", "iBanking", "mCash" },
                Website = "https://www.islamibankbd.com"
            }
        };

        var newProfiles = seedProfiles.Where(p => !existingProfileNames.Contains(p.Name)).ToList();
        if (newProfiles.Count > 0)
            await bankDb.BankProfiles.AddRangeAsync(newProfiles);

        await bankDb.SaveChangesAsync();
    }
}
