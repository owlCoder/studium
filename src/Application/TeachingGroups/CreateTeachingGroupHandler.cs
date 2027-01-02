using Domain.Results;
using Domain.TeachingGroups;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Application.TeachingGroups;

public class CreateTeachingGroupHandler
{
    private readonly ITeachingGroupRepository _repository;

    public CreateTeachingGroupHandler(ITeachingGroupRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<TeachingGroupResponse>> HandleAsync(
        CreateTeachingGroupRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.TryParse<GroupType>(request.Type, true, out var groupType))
        {
            return Result<TeachingGroupResponse>.Failure(
                GroupErrors.Invalid($"Nepoznat tip grupe: {request.Type}"));
        }

        var group = TeachingGroup.Create(
            Guid.NewGuid(),
            request.CourseExecutionId,
            request.Code,
            request.Name,
            groupType,
            request.Capacity);

        if (!group.IsSuccess)
        {
            return Result<TeachingGroupResponse>.Failure(group.Error);
        }

        var response = await _repository.CreateAsync(group.Value, cancellationToken);
        return Result<TeachingGroupResponse>.Success(response);
    }
}
