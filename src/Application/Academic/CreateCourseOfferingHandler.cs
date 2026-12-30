using Application.Access;
using Application.Courses;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// ST-004: otvaranje izvođenja predmeta u akademskoj godini.
/// Vraća Result: Id novog izvođenja ili razlog odbijanja. Ne baca izuzetke.
/// </summary>
public sealed class CreateCourseOfferingHandler
{
    private readonly ICourseOfferingRepository _offerings;
    private readonly IAcademicYearRepository _years;
    private readonly ICourseReader _courses;

    public CreateCourseOfferingHandler(
        ICourseOfferingRepository offerings,
        IAcademicYearRepository years,
        ICourseReader courses)
    {
        _offerings = offerings;
        _years = years;
        _courses = courses;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateCourseOfferingCommand command,
        CancellationToken cancellationToken = default)
    {
        // ST-002: izvođenje može otvoriti samo prijavljen administrator.
        if (command.RequestedBy is null)
        {
            return Result<Guid>.Failure("Korisnik nije prijavljen.");
        }

        if (command.RequestedBy.Role != UserRole.Administrator)
        {
            return Result<Guid>.Failure("Samo administrator može otvoriti izvođenje predmeta.");
        }

        var allCourses = await _courses.ListAsync(cancellationToken);
        var course = allCourses.FirstOrDefault(c => c.Id == command.CourseId);
        if (course is null)
        {
            return Result<Guid>.Failure("Predmet ne postoji.");
        }

        if (!course.IsActive)
        {
            return Result<Guid>.Failure(
                $"Predmet {course.Code} je deaktiviran i ne može imati novo izvođenje.");
        }

        var yearResult = await _years.ListByIdAsync(
        command.AcademicYearId, cancellationToken);

        if (yearResult.IsFailure)
        {
            return Result<Guid>.Failure(yearResult.Error);
        }

        var years = yearResult.Value!;

        if (years.Count == 0)
        {
            return Result<Guid>.Failure(
                "Akademska godina ne postoji.");
        }

        var year = years[0];

        var created = CourseOffering.Create(Guid.NewGuid(), course.Id, year.Id);
        if (created.IsFailure)
        {
            return Result<Guid>.Failure(created.Error);
        }

        var offering = created.Value!;
        if (!await _offerings.TryAddAsync(offering, cancellationToken))
        {
            return Result<Guid>.Failure(
                $"Izvođenje predmeta {course.Code} za godinu {year.Label} već postoji.");
        }

        return Result<Guid>.Success(offering.Id);
    }
}
