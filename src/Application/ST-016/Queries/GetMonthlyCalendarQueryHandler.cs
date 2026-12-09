using MediatR;
using Studium.Application.ST016.DTOs;
using Studium.Domain.ST016.Repositories;

namespace Studium.Application.ST016.Queries;

public class GetMonthlyCalendarQueryHandler(ICalendarReadRepository _repository) 
    : IRequestHandler<GetMonthlyCalendarQuery, IEnumerable<CalendarEventDto>>
{
    public async Task<IEnumerable<CalendarEventDto>> Handle(GetMonthlyCalendarQuery request, CancellationToken ct)
    {
        if (request.IzvodjenjeId == Guid.Empty)
            throw new ArgumentException("Identifikator izvođenja predmeta je obavezan.", nameof(request.IzvodjenjeId));

        if (request.KorisnikId == Guid.Empty)
            throw new ArgumentException("Identifikator korisnika je obavezan.", nameof(request.KorisnikId));

        if (request.Godina is < 2000 or > 2100)
            throw new ArgumentOutOfRangeException(nameof(request.Godina), "Godina mora biti u opsegu 2000–2100.");

        if (request.Mesec is < 1 or > 12)
            throw new ArgumentOutOfRangeException(nameof(request.Mesec), "Mesec mora biti između 1 i 12.");

        var events = await _repository.GetMonthlyEventsAsync(
            request.IzvodjenjeId,
            request.KorisnikId,
            request.Godina,
            request.Mesec,
            ct);

        return events
            .OrderBy(e => e.Vreme)
            .Select(e => new CalendarEventDto(
                e.Naziv,
                e.Vreme,
                e.Vrsta.ToString(),
                e.UrlVeze,
                e.NapomenaProduzenja
            ));
    }
}