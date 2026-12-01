using Domain.Courses;

namespace Application.Courses;

public sealed class SearchCoursesHandler
{
    private readonly ICourseReader _reader;

    public SearchCoursesHandler(ICourseReader reader)
    {
        _reader = reader;
    }

    public async Task<IReadOnlyList<CourseSearchResult>> HandleAsync(string? query,
                              CancellationToken cancellationToken = default)
    {
        var term = query?.Trim();
        var courses = await _reader.ListAsync(cancellationToken);

        var matching = courses.Where(course => Matches(course, term));
        var ordered = matching.OrderBy(Course => Course.Code, StringComparer.OrdinalIgnoreCase);

        return ordered.Select(ToResult).ToArray();
    }

    private static bool Matches(Course course, string? term) =>
           string.IsNullOrEmpty(term)
        || course.Code.Contains(term, StringComparison.OrdinalIgnoreCase)
        || course.Name.Contains(term, StringComparison.OrdinalIgnoreCase);

    private static CourseSearchResult ToResult(Course course) =>
        new(course.Id, course.Code, course.Name, course.Description, course.IsActive);
}
