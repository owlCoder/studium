using Application.Access;
using Domain.Academic;

namespace Application.Academic;

/// <summary>Zahtev za pregled: ko traži i za koju akademsku godinu.</summary>
public sealed record GetAcademicYearOverviewQuery(UserContext RequestedBy, Guid AcademicYearId);

/// <summary>Jedno izvođenje u pregledu godine: predmet, stanje, arhiviranost i odgovorni nastavnik.</summary>
public sealed record OfferingOverviewItem(
    Guid OfferingId,
    string CourseCode,
    string CourseName,
    OfferingState State,
    bool IsArchived,
    string ResponsibleTeacher);

/// <summary>Pregled akademske godine sa svim njenim izvođenjima (lista je prazna, nikad null).</summary>
public sealed record AcademicYearOverview(
    Guid AcademicYearId,
    string Label,
    DateTime StartsAt,
    DateTime EndsAt,
    IReadOnlyList<OfferingOverviewItem> Offerings);
