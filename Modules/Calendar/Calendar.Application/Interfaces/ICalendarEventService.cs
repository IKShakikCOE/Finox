using Calendar.Application.DTOs;

namespace Calendar.Application.Interfaces;

public interface ICalendarEventService
{
    Task<IReadOnlyList<CalendarEventDto>> ListAsync(DateOnly? from, DateOnly? to, CancellationToken ct);
    Task<CalendarEventDto> GetByIdAsync(Guid id, CancellationToken ct);
    Task<CalendarEventDto> CreateAsync(SaveCalendarEventRequest request, CancellationToken ct);
    Task<CalendarEventDto> UpdateAsync(Guid id, SaveCalendarEventRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}
