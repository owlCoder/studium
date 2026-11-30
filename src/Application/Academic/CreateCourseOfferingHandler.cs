using Application.Courses;
using Domain.Academic;

namespace Application.Academic;

/// <summary>
/// Otvaranje izvođenja predmeta u akademskoj godini (ST-004).
/// Svaka provera vraća OfferingResult sa porukom umesto izuzetka.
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

    public async Task<OfferingResult> HandleAsync(
        CreateCourseOfferingCommand command,
        CancellationToken cancellationToken = default)
    {
        var allCourses = await _courses.ListAsync(cancellationToken);
        var course = allCourses.FirstOrDefault(c => c.Id == command.CourseId);
        if (course is null)
        {
            return OfferingResult.Failure("Predmet ne postoji.");
        }

        if (!course.IsActive)
        {
            return OfferingResult.Failure(
                $"Predmet {course.Code} je deaktiviran i ne može imati novo izvođenje.");
        }

        var year = await _years.GetByIdAsync(command.AcademicYearId, cancellationToken);
        if (year is null)
        {
            return OfferingResult.Failure("Akademska godina ne postoji.");
        }

        var offering = new CourseOffering(Guid.NewGuid(), course.Id, year.Id);

        if (!await _offerings.TryAddAsync(offering, cancellationToken))
        {
            return OfferingResult.Failure(
                $"Izvođenje predmeta {course.Code} za godinu {year.Label} već postoji.");
        }

        return OfferingResult.Success(offering.Id);
    }
}
