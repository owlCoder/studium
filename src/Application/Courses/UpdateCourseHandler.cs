using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

/// <summary>
/// Menja podatke postojećeg kataloškog predmeta.
/// </summary>
public sealed class UpdateCourseHandler
{
    private readonly ICourseManagementRepository _repository;
    private readonly ICourseOfferingLookup _offeringLookup;

    public UpdateCourseHandler(
        ICourseManagementRepository repository,
        ICourseOfferingLookup offeringLookup)
    {
        _repository = repository
            ?? throw new ArgumentNullException(nameof(repository));

        _offeringLookup = offeringLookup
            ?? throw new ArgumentNullException(nameof(offeringLookup));
    }

    public async Task<Result> HandleAsync(
        UpdateCourseCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Course? course;

        try
        {
            course = await _repository.GetByIdAsync(
                command.CourseId,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Result.Failure(UpdateCourseErrorCodes.RequestCancelled);
        }
        catch (Exception)
        {
            return Result.Failure(UpdateCourseErrorCodes.CoursesUnavailable);
        }

        if (course is null)
        {
            return Result.Failure(UpdateCourseErrorCodes.CourseNotFound);
        }

        try
        {
            course.Update(
                command.Code,
                command.Name,
                command.Description,
                _offeringLookup);
        }
        catch (ArgumentException)
        {
            return Result.Failure(UpdateCourseErrorCodes.InvalidCourseData);
        }
        catch (InvalidOperationException)
        {
            // Course.Update baca ovaj izuzetak kada postoje aktivna izvođenja
            // i pokušava se promena oznake predmeta.
            return Result.Failure(UpdateCourseErrorCodes.CourseCodeLocked);
        }

        try
        {
            await _repository.UpdateAsync(course, cancellationToken);

            return Result.Success();
        }
        catch (KeyNotFoundException)
        {
            return Result.Failure(UpdateCourseErrorCodes.CourseNotFound);
        }
        catch (InvalidOperationException)
        {
            // Repozitorijum odbija oznaku koja već pripada drugom predmetu.
            return Result.Failure(UpdateCourseErrorCodes.DuplicateCourseCode);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Result.Failure(UpdateCourseErrorCodes.RequestCancelled);
        }
        catch (Exception)
        {
            return Result.Failure(UpdateCourseErrorCodes.CoursesUnavailable);
        }
    }
}
