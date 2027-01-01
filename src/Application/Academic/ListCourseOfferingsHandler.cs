using Application.Access;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// ST-004: istorija izvođenja jednog predmeta kroz akademske godine (najnovija godina prva).
/// Vidi je samo administrator. Greške vraća kroz Result, ne baca izuzetke i ne vraća null:
/// predmet bez izvođenja daje praznu listu.
/// </summary>
public sealed class ListCourseOfferingsHandler
{
    private const string UnknownYearLabel = "Nepoznata godina";

    private readonly ICourseOfferingHistoryReader _offerings;
    private readonly IAcademicYearRepository _years;

    public ListCourseOfferingsHandler(ICourseOfferingHistoryReader offerings, IAcademicYearRepository years)
    {
        _offerings = offerings;
        _years = years;
    }

    public async Task<Result<IReadOnlyList<CourseOfferingHistoryItem>>> HandleAsync(
        ListCourseOfferingsQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!query.RequestedBy.IsValid)
        {
            return Result<IReadOnlyList<CourseOfferingHistoryItem>>.Failure("Korisnik nije prijavljen.");
        }

        if (query.RequestedBy.Role != UserRole.Administrator)
        {
            return Result<IReadOnlyList<CourseOfferingHistoryItem>>.Failure(
                "Samo administrator može videti istoriju izvođenja predmeta.");
        }

        if (query.CourseId == Guid.Empty)
        {
            return Result<IReadOnlyList<CourseOfferingHistoryItem>>.Failure(
                "Identifikator predmeta nije ispravan.");
        }

        var offerings = await _offerings.ListByCourseAsync(query.CourseId, cancellationToken);
        var years = (await _years.ListAsync(cancellationToken)).ToDictionary(year => year.Id);

        IReadOnlyList<CourseOfferingHistoryItem> history = offerings
            .Select(offering => ToItem(offering, years))
            .OrderByDescending(item => item.AcademicYearStartsAt)
            .ThenBy(item => item.AcademicYearLabel, StringComparer.Ordinal)
            .ToList();

        return Result<IReadOnlyList<CourseOfferingHistoryItem>>.Success(history);
    }

    // Godina koja se ne nađe prikazuje se kao "Nepoznata godina" i ide na kraj liste.
    private static CourseOfferingHistoryItem ToItem(
        CourseOffering offering,
        IReadOnlyDictionary<Guid, AcademicYear> years)
    {
        var label = UnknownYearLabel;
        var startsAt = DateTime.MinValue;

        if (years.TryGetValue(offering.AcademicYearId, out var year))
        {
            label = year.Label;
            startsAt = year.StartsAt;
        }

        return new CourseOfferingHistoryItem(
            offering.Id,
            offering.AcademicYearId,
            label,
            startsAt,
            offering.State,
            offering.IsArchived);
    }
}
