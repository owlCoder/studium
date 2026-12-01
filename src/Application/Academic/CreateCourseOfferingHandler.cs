using Application.Courses;
using Domain.Academic;
using Domain.Common;

namespace Application.Academic;

/// <summary>
/// Otvaranje izvođenja predmeta u akademskoj godini (ST-004).
/// Vraća Id novog izvođenja ili poruku zašto nije otvoreno, bez izuzetaka.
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

        var year = await _years.GetByIdAsync(command.AcademicYearId, cancellationToken);
        if (year is null)
        {
            return Result<Guid>.Failure("Akademska godina ne postoji.");
        }

        var offering = new CourseOffering(Guid.NewGuid(), course.Id, year.Id);

        if (!await _offerings.TryAddAsync(offering, cancellationToken))
        {
            return Result<Guid>.Failure(
                $"Izvođenje predmeta {course.Code} za godinu {year.Label} već postoji.");
        }

        return Result<Guid>.Success(offering.Id);
    }
}
