using Tracker.Application.DTOs.Debts;
using Tracker.Domain;

namespace Tracker.Application.Interfaces;

public interface IDebtService
{
    Task<IReadOnlyList<DebtDto>> GetAllAsync(DebtType? type, DebtStatus? status, CancellationToken ct);
    Task<DebtDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<DebtRepaymentDto>> GetRepaymentsAsync(Guid debtId, CancellationToken ct);
    Task<DebtDto> CreateAsync(CreateDebtRequest request, CancellationToken ct);
    Task<DebtDto> UpdateAsync(Guid id, UpdateDebtRequest request, CancellationToken ct);
    Task<DebtDto> SettleAsync(Guid id, SettleDebtRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
