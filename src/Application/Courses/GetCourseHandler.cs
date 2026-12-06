using Domain.Common;
using Domain.Courses;
namespace Application.Courses;

public sealed class GetCourseHandler
{
    private readonly ICourseReader _reader;

    public GetCourseHandler(ICourseReader reader)
    {
        _reader = reader;
    }

    public async Task<Result<CourseDetails>> HandleAsync(Guid id, CancellationToken cancellationToken = default)
    {
        Course? course;

        try
        {
            course = await _reader.FindByIdAsync(id, cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return Result<CourseDetails>.Failure(CourseErrorCodes.RequestCancelled);
        }
        catch (Exception)
        {
            // Granica prema infrastrukturi koja može da baci izuzetak (ADR-0005/0006).
            return Result<CourseDetails>.Failure(CourseErrorCodes.CoursesUnavailable);
        }

        if (course is null)
        {
            return Result<CourseDetails>.Failure(CourseErrorCodes.CourseNotFound);
        }

        return Result<CourseDetails>.Success(new CourseDetails(
            course.Id, course.Code, course.Name, course.Description, course.IsActive));
    }
}
