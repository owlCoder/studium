using Application.Access;
using Application.Courses;
using Application.Staff;
using Domain.Common;
using Domain.Staff;

namespace Application.Academic;

/// <summary>
/// ST-004: pregled akademske godine sa svim izvođenjima (predmet, stanje, arhiviranost, odgovorni nastavnik).
/// Vidi ga samo administrator. Greške vraća kroz Result, ne baca izuzetke.
/// </summary>
public sealed class GetAcademicYearOverviewHandler
{
    public const string NoResponsibleTeacher = "Nije dodeljen";
    public const string UnknownCourseCode = "?";
    public const string UnknownCourseName = "Predmet nije u katalogu";

    private readonly IAcademicYearRepository _years;
    private readonly ICourseOfferingRepository _offerings;
    private readonly ICourseReader _courses;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;

    public GetAcademicYearOverviewHandler(
        IAcademicYearRepository years,
        ICourseOfferingRepository offerings,
        ICourseReader courses,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users)
    {
        _years = years;
        _offerings = offerings;
        _courses = courses;
        _assignments = assignments;
        _users = users;
    }

    public async Task<Result<AcademicYearOverview>> HandleAsync(
        GetAcademicYearOverviewQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query is null || query.RequestedBy is null)
        {
            return Result<AcademicYearOverview>.Failure("Korisnik nije prijavljen.");
        }

        if (query.RequestedBy.Role != UserRole.Administrator)
        {
            return Result<AcademicYearOverview>.Failure(
                "Samo administrator može videti pregled akademske godine.");
        }

        var yearResult = await _years.ListByIdAsync(
        query.AcademicYearId, cancellationToken);

        if (yearResult.IsFailure)
        {
            return Result<AcademicYearOverview>.Failure(
                yearResult.Error);
        }

        var years = yearResult.Value!;

        if (years.Count == 0)
        {
            return Result<AcademicYearOverview>.Failure(
                "Akademska godina ne postoji.");
        }

        var year = years[0];

        var offerings = await _offerings.ListByYearAsync(year.Id, cancellationToken);
        var courses = await _courses.ListAsync(cancellationToken);

        var items = new List<OfferingOverviewItem>();
        foreach (var offering in offerings)
        {
            var course = courses.FirstOrDefault(c => c.Id == offering.CourseId);
            var responsible = await ResponsibleTeacherNameAsync(offering.Id, cancellationToken);

            items.Add(new OfferingOverviewItem(
                offering.Id,
                course?.Code ?? UnknownCourseCode,
                course?.Name ?? UnknownCourseName,
                offering.State,
                offering.IsArchived,
                responsible));
        }

        var sorted = items.OrderBy(i => i.CourseCode, StringComparer.OrdinalIgnoreCase).ToList();

        return Result<AcademicYearOverview>.Success(
            new AcademicYearOverview(year.Id, year.Label, year.StartsAt, year.EndsAt, sorted));
    }

    // Odgovorni nastavnik je aktivno angažovanje sa ulogom ResponsibleTeacher; uklonjeni se ne računaju.
    private async Task<string> ResponsibleTeacherNameAsync(
     Guid offeringId,
     CancellationToken cancellationToken)
    {
        var active = await _assignments.ListActiveByOfferingAsync(
            offeringId, cancellationToken);

        foreach (var assignment in active)
        {
            if (assignment.Responsibility != Responsibility.ResponsibleTeacher)
            {
                continue;
            }

            var users = await _users.ListByIdAsync(
                assignment.UserId, cancellationToken);

            if (users.Count == 0)
            {
                return NoResponsibleTeacher;
            }

            var user = users[0];

            return $"{user.FirstName} {user.LastName}";
        }

        return NoResponsibleTeacher;
    }
}
