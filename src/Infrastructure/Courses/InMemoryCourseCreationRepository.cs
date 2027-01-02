using Application.Courses;
using Domain.Common;
using Domain.Courses;

namespace Infrastructure.Courses;

/// <summary>
/// Memorijska implementacija porta za kreiranje predmeta.
/// </summary>
public sealed class InMemoryCourseCreationRepository
    : ICourseCreationRepository
{
    private readonly InMemoryCourseStore? _store;

    public InMemoryCourseCreationRepository(
        InMemoryCourseStore? store)
    {
        _store = store;
    }

    // Kompatibilnost sa postojećim pozivaocima.
    // Novi CreateCourseHandler ne koristi ove metode.

    public async Task<bool> ExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        var result = await TryExistsByCodeAsync(
            code,
            cancellationToken);

        return result.IsSuccess && result.Value == true;
    }

    public async Task AddAsync(
        Course course,
        CancellationToken cancellationToken = default)
    {
        _ = await TryAddAsync(
            course,
            cancellationToken);
    }

    public Task<Result<bool>> TryExistsByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(
                Result<bool>.Failure(
                    CreateCourseErrorCodes.RequestCancelled,
                    false));
        }

        if (_store is null)
        {
            return Task.FromResult(
                Result<bool>.Failure(
                    CreateCourseErrorCodes.CourseStorageUnavailable,
                    false));
        }

        if (string.IsNullOrWhiteSpace(code))
        {
            return Task.FromResult(
                Result<bool>.Success(false));
        }

        try
        {
            var normalizedCode = code.Trim();

            lock (_store.SyncRoot)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return Task.FromResult(
                        Result<bool>.Failure(
                            CreateCourseErrorCodes.RequestCancelled,
                            false));
                }

                var exists = _store.CoursesById.Values.Any(
                    course =>
                        string.Equals(
                            course.Code,
                            normalizedCode,
                            StringComparison.OrdinalIgnoreCase));

                return Task.FromResult(
                    Result<bool>.Success(exists));
            }
        }
        catch (Exception)
        {
            return Task.FromResult(
                Result<bool>.Failure(
                    CreateCourseErrorCodes.CourseStorageUnavailable,
                    false));
        }
    }

    public Task<Result> TryAddAsync(
        Course? course,
        CancellationToken cancellationToken = default)
    {
        if (course is null ||
            course.Id == Guid.Empty ||
            string.IsNullOrWhiteSpace(course.Code) ||
            string.IsNullOrWhiteSpace(course.Name))
        {
            return Task.FromResult(
                Result.Failure(
                    CreateCourseErrorCodes.InvalidCourseData));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromResult(
                Result.Failure(
                    CreateCourseErrorCodes.RequestCancelled));
        }

        if (_store is null)
        {
            return Task.FromResult(
                Result.Failure(
                    CreateCourseErrorCodes.CourseStorageUnavailable));
        }

        try
        {
            lock (_store.SyncRoot)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    return Task.FromResult(
                        Result.Failure(
                            CreateCourseErrorCodes.RequestCancelled));
                }

                if (_store.CoursesById.ContainsKey(course.Id))
                {
                    return Task.FromResult(
                        Result.Failure(
                            CreateCourseErrorCodes.DuplicateCourseId));
                }

                var codeExists = _store.CoursesById.Values.Any(
                    existing =>
                        string.Equals(
                            existing.Code,
                            course.Code,
                            StringComparison.OrdinalIgnoreCase));

                if (codeExists)
                {
                    return Task.FromResult(
                        Result.Failure(
                            CreateCourseErrorCodes.DuplicateCourseCode));
                }

                if (!_store.CoursesById.TryAdd(course.Id, course))
                {
                    return Task.FromResult(
                        Result.Failure(
                            CreateCourseErrorCodes.DuplicateCourseId));
                }

                return Task.FromResult(Result.Success());
            }
        }
        catch (Exception)
        {
            return Task.FromResult(
                Result.Failure(
                    CreateCourseErrorCodes.CourseStorageUnavailable));
        }
    }
}
