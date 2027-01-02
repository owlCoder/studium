using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

/// <summary>
/// ST-003: kreiranje predmeta bez prijavljivanja očekivanih
/// grešaka izuzecima.
/// </summary>
public sealed class CreateCourseHandler
{
    private readonly ICourseCreationRepository? _repository;

    public CreateCourseHandler(ICourseCreationRepository? repository)
    {
        _repository = repository;
    }

    public async Task<Result<Guid>> HandleAsync(
        CreateCourseCommand? command,
        CancellationToken cancellationToken = default)
    {
        if (command is null ||
            string.IsNullOrWhiteSpace(command.Code) ||
            string.IsNullOrWhiteSpace(command.Name))
        {
            return Failure(
                CreateCourseErrorCodes.InvalidCourseData);
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Failure(
                CreateCourseErrorCodes.RequestCancelled);
        }

        if (_repository is null)
        {
            return Failure(
                CreateCourseErrorCodes.CourseStorageUnavailable);
        }

        Course course;

        try
        {
            course = new Course(
                Guid.NewGuid(),
                command.Code,
                command.Name,
                command.Description ?? string.Empty);
        }
        catch (ArgumentException)
        {
            // Postojeći Course konstruktor baca ArgumentException
            // za neispravne podatke.
            //
            // Ne menjamo deljeni domen, već grešku prevodimo
            // u Result na granici Application sloja.

            return Failure(
                CreateCourseErrorCodes.InvalidCourseData);
        }

        Result<bool>? exists;

        try
        {
            exists = await _repository.TryExistsByCodeAsync(
                course.Code,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Failure(
                CreateCourseErrorCodes.RequestCancelled);
        }
        catch (Exception)
        {
            return Failure(
                CreateCourseErrorCodes.CourseStorageUnavailable);
        }

        if (exists is null)
        {
            return Failure(
                CreateCourseErrorCodes.CourseStorageUnavailable);
        }

        if (exists.IsFailure)
        {
            return Failure(exists.Error);
        }

        if (exists.Value == true)
        {
            return Failure(
                CreateCourseErrorCodes.DuplicateCourseCode);
        }

        Result? added;

        try
        {
            added = await _repository.TryAddAsync(
                course,
                cancellationToken);
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            return Failure(
                CreateCourseErrorCodes.RequestCancelled);
        }
        catch (Exception)
        {
            return Failure(
                CreateCourseErrorCodes.CourseStorageUnavailable);
        }

        if (added is null)
        {
            return Failure(
                CreateCourseErrorCodes.CourseStorageUnavailable);
        }

        return added.IsSuccess
            ? Result<Guid>.Success(course.Id)
            : Failure(added.Error);
    }

    private static Result<Guid> Failure(string errorCode)
    {
        return Result<Guid>.Failure(
            errorCode,
            Guid.Empty);
    }
}
