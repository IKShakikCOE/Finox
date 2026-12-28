using Income.Application.DTOs;
using Income.Domain;

namespace Income.Application.Interfaces;

public interface IIncomeRecordService
{
    Task<IReadOnlyList<IncomeRecordDto>> ListAsync(short? fiscalYear, IncomeCategory? category, CancellationToken ct);
    Task<IncomeRecordDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IncomeRecordDto> CreateAsync(SaveIncomeRecordRequest request, CancellationToken ct);
    Task<IncomeRecordDto> UpdateAsync(Guid id, SaveIncomeRecordRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IEmploymentHistoryService
{
    Task<IReadOnlyList<EmploymentHistoryDto>> ListAsync(CancellationToken ct);
    Task<EmploymentHistoryDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<EmploymentHistoryDto> CreateAsync(SaveEmploymentHistoryRequest request, CancellationToken ct);
    Task<EmploymentHistoryDto> UpdateAsync(Guid id, SaveEmploymentHistoryRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface ISalaryBreakdownService
{
    Task<IReadOnlyList<SalaryBreakdownProfileDto>> ListAsync(CancellationToken ct);
    Task<SalaryBreakdownProfileDto?> GetCurrentAsync(CancellationToken ct);
    Task<SalaryBreakdownProfileDto> CreateAsync(SaveSalaryBreakdownRequest request, CancellationToken ct);
    Task<SalaryBreakdownProfileDto> UpdateAsync(Guid id, SaveSalaryBreakdownRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
