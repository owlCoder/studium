
namespace Application.Courses;

public sealed class GetCourseHandler
{
    private readonly ICourseReader _reader;

    public GetCourseHandler(ICourseReader reader)
    {
        _reader = reader;
    }

    public async Task<CourseDetails?> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var course = await _reader.FindByIdAsync(id,cancellationToken);

        return course is null ? null : new CourseDetails(course.Id, course.Code, course.Name,
                                course.Description, course.IsActive);
    }
}
