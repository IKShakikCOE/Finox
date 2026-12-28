namespace Bank.Application.DTOs;

public sealed record BankDto(Guid Id, string Name, string? Logo);

public sealed record BankProductDto(
    Guid Id,
    Guid BankId,
    string BankName,
    string Category,
    string Name,
    decimal InterestRate,
    decimal? MinDeposit,
    string? Tenure,
    IReadOnlyList<string> Features,
    string? Eligibility);

public sealed record BankProfileDto(
    Guid Id,
    Guid? BankId,
    string Name,
    string? Type,
    int? Established,
    string? AuthorizedCapital,
    string? PaidUpCapital,
    string? TotalAssets,
    int? Branches,
    int? AtmBooths,
    int? Employees,
    string? Chairman,
    string? Md,
    string? Headquarters,
    string? SwiftCode,
    string? Rating,
    string? RatingAgency,
    string? RiskLevel,
    decimal? NplRatio,
    IReadOnlyList<string> Services,
    IReadOnlyList<string> DigitalServices,
    string? Website);
