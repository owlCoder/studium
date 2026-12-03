
using System;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

public sealed class UpdateCourseHandler
{
    private readonly ICourseRepository _repository;
    private readonly ICourseOfferingLookup _offeringLookup;

    public UpdateCourseHandler(ICourseRepository repository, ICourseOfferingLookup offeringLookup)
    {
        _repository = repository;
        _offeringLookup = offeringLookup;
    }

    public async Task<Result> HandleAsync(UpdateCourseCommand command, CancellationToken cancellationToken = default)
    {
        var course = await _repository.GetByIdAsync(command.CourseId, cancellationToken);

        if (course is null)
            return Result.Failure("Predmet nije pronađen.", CourseErrorCodes.CourseNotFound);

        string normalizedCode = command.Code?.Trim().ToUpperInvariant() ?? string.Empty;

        if (!string.Equals(course.Code, normalizedCode, StringComparison.OrdinalIgnoreCase) && await _repository.ExistsByCodeAsync(normalizedCode, cancellationToken))
            return Result.Failure($"Predmet sa oznakom '{normalizedCode}' već postoji.", CourseErrorCodes.DuplicateCourseCode);

        var updateResult = course.Update(normalizedCode, command.Name, command.Description, _offeringLookup);

        if (updateResult.IsFailure)
            return updateResult;

        var repositoryResult = await _repository.UpdateAsync(course, cancellationToken);

        if (repositoryResult.IsFailure)
            return repositoryResult;

        return Result.Success();
    }
}
