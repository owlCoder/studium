namespace Studium.Domain.ST016.Repositories;

using Studium.Domain.ST016.ValueObjects;

public interface ICalendarReadRepository
{
    Task<IEnumerable<CalendarEvent>> GetMonthlyEventsAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        int godina,
        int mesec,
        CancellationToken ct);

    Task<IEnumerable<CalendarEvent>> GetDailyEventsAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        DateOnly datum,
        CancellationToken ct);

    Task<bool> MozePristupitiIzvoruAsync(
        Guid izvodjenjeId,
        Guid korisnikId,
        Guid izvorId,
        CancellationToken ct);
}