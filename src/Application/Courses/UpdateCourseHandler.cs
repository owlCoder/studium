using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Domain.Common;
using Domain.Courses;

namespace Application.Courses;

public sealed class UpdateCourseHandler
{
    private readonly ICourseManagementRepository _repository;
    private readonly ICourseOfferingLookup _offeringLookup;

    public UpdateCourseHandler(ICourseManagementRepository repository, ICourseOfferingLookup offeringLookup)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _offeringLookup = offeringLookup ?? throw new ArgumentNullException(nameof(offeringLookup));
    }

    public async Task<Result> HandleAsync(UpdateCourseCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var course = await _repository.GetByIdAsync(command.CourseId, cancellationToken);

        if (course is null)
            return Result.Failure("Predmet nije pronađen.", CourseErrorCodes.CourseNotFound);

        var updateResult = course.Update(command.Code, command.Name, command.Description, _offeringLookup);

        if (updateResult.IsFailure)
            return updateResult;

        try
        {
            await _repository.UpdateAsync(course, cancellationToken);
            return Result.Success();
        }
        catch (KeyNotFoundException)
        {
            return Result.Failure("Predmet nije pronađen.", CourseErrorCodes.CourseNotFound);
        }
        catch (InvalidOperationException ex)
        {
            return Result.Failure(ex.Message, CourseErrorCodes.DuplicateCourseCode);
        }
    }
}
