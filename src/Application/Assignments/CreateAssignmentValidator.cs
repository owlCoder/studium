using Domain.Assignments;
using Domain.Results;

namespace Application.Assignments;

public static class CreateAssignmentValidator
{
    public static Result Validate(CreateAssignmentCommand? command)
    {
        if (command is null)
            return Result.Failure(new("MissingCommand", "Podaci zadatka su obavezni."));

        return Assignment.ValidateDraftDetails(command.CourseOfferingId, command.Title);
    }
}
