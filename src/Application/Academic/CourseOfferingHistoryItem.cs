using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// ST-004: jedno izvođenje predmeta u istoriji – akademska godina, stanje i da li je arhivirano.
/// </summary>
public sealed record CourseOfferingHistoryItem(
    Guid OfferingId,
    Guid AcademicYearId,
    string AcademicYearLabel,
    DateTime AcademicYearStartsAt,
    OfferingState State,
    bool IsArchived);
