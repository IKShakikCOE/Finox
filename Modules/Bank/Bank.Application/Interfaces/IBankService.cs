using Bank.Application.DTOs;

namespace Bank.Application.Interfaces;

public interface IBankService
{
    Task<IReadOnlyList<BankDto>> GetBanksAsync(CancellationToken ct);
    Task<IReadOnlyList<BankProductDto>> GetProductsAsync(string? category, Guid? bankId, CancellationToken ct);
    Task<IReadOnlyList<BankProfileDto>> GetProfilesAsync(CancellationToken ct);
    Task<BankProfileDto> GetProfileByIdAsync(Guid id, CancellationToken ct);
}
