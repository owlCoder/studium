using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

/// Slučaj upotrebe "Pretraga predmeta" (ST-003). Očekivani neuspeh se vraća kao Result
/// sa šifrom, bez izuzetaka. Prazna lista rezultata je uspeh, a ne greška.
public sealed class SearchCoursesHandler
{
    public const int MaxQueryLength = 100;

    private readonly ICourseReader _reader;

    public SearchCoursesHandler(ICourseReader reader)
    {
        _reader = reader;
    }

    public async Task<Result<IReadOnlyList<CourseSearchResult>>> HandleAsync(
        string? query,
        CancellationToken cancellationToken = default)
    {
        var term = query?.Trim();

        if (term is { Length: > MaxQueryLength })
        {
            return Fail(CourseErrorCodes.QueryTooLong);
        }

        IReadOnlyList<Course> courses;

        try
        {
            courses = await _reader.ListAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Fail(CourseErrorCodes.RequestCancelled);
        }
        catch (Exception)
        {
            // Granica prema infrastrukturi koja može da baci izuzetak (ADR-0005/0006).
            return Fail(CourseErrorCodes.CoursesUnavailable);
        }

        var matching = courses.Where(course => Matches(course, term));
        var ordered = matching.OrderBy(course => course.Code, StringComparer.OrdinalIgnoreCase);

        return Result<IReadOnlyList<CourseSearchResult>>.Success(ordered.Select(ToResult).ToArray());
    }

    private static Result<IReadOnlyList<CourseSearchResult>> Fail(string errorCode) =>
        Result<IReadOnlyList<CourseSearchResult>>.Failure(
            errorCode, Array.Empty<CourseSearchResult>());

    private static bool Matches(Course course, string? term) =>
           string.IsNullOrEmpty(term)
        || course.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
        || course.Name.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static CourseSearchResult ToResult(Course course) =>
        new(course.Id, course.Code, course.Name, course.Description, course.IsActive);
}
