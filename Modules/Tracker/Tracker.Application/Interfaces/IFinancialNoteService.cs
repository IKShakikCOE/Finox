using Tracker.Application.DTOs.Notes;
using Tracker.Domain;

namespace Tracker.Application.Interfaces;

public interface IFinancialNoteService
{
    Task<IReadOnlyList<FinancialNoteDto>> GetAllAsync(NoteCategory? category, bool remindersOnly, CancellationToken ct);
    Task<FinancialNoteDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<FinancialNoteDto> CreateAsync(CreateFinancialNoteRequest request, CancellationToken ct);
    Task<FinancialNoteDto> UpdateAsync(Guid id, UpdateFinancialNoteRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
