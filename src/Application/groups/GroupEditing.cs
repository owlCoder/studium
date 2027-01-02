using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Application.Groups;

public record UpdateGroupCommand(Guid GroupId, string Name);

public class UpdateGroupHandler
{
    private readonly IGroupRepository _groups;

    public UpdateGroupHandler(IGroupRepository groups)
    {
        _groups = groups;
    }

    public async Task<Result<Domain.Entities.Group>> Handle(
        UpdateGroupCommand request,
        CancellationToken cancellationToken = default)
    {
        if (request == null)
        {
            return Result<Domain.Entities.Group>.Failure(GroupErrors.Invalid("Zahtev ne moze biti prazan!"));
        }

        if (request.GroupId == Guid.Empty)
        {
            return Result<Domain.Entities.Group>.Failure(GroupErrors.Invalid("ID grupe ne moze biti prazan!"));
        }

        var group = await _groups.GetByIdAsync(request.GroupId, cancellationToken);
        if (group == null)
        {
            return Result<Domain.Entities.Group>.Failure(GroupErrors.NotFound("Navedena grupa ne postoji."));
        }

        var renamed = group.Rename(request.Name);
        if (!renamed.IsSuccess)
        {
            return Result<Domain.Entities.Group>.Failure(renamed.Error);
        }

        if (!await _groups.UpdateAsync(group, cancellationToken))
        {
            return Result<Domain.Entities.Group>.Failure(GroupErrors.NotFound("Navedena grupa ne postoji."));
        }

        return Result<Domain.Entities.Group>.Success(group);
    }
}

public record DeleteGroupCommand(Guid GroupId);

public class DeleteGroupHandler
{
    private readonly IGroupRepository _groups;
    private readonly IGroupMembershipRepository _memberships;

    public DeleteGroupHandler(IGroupRepository groups, IGroupMembershipRepository memberships)
    {
        _groups = groups;
        _memberships = memberships;
    }

    public async Task<Result> Handle(
        DeleteGroupCommand request,
        CancellationToken cancellationToken = default)
    {
        if (request == null) return Result.Failure(GroupErrors.Invalid("Zahtev ne moze biti prazan!"));
        if (request.GroupId == Guid.Empty) return Result.Failure(GroupErrors.Invalid("ID grupe ne moze biti prazan!"));

        var group = await _groups.GetByIdAsync(request.GroupId, cancellationToken);
        if (group == null)
        {
            return Result.Failure(GroupErrors.NotFound("Navedena grupa ne postoji."));
        }

        var memberships = await _memberships.GetByGroupIdAsync(request.GroupId, cancellationToken);
        var activeCount = memberships.Count(m => m.IsActive);

        if (activeCount > 0)
        {
            return Result.Failure(GroupErrors.Conflict(
                $"Grupa ima aktivnih clanstava ({activeCount}) i ne moze se obrisati."));
        }

        if (!await _groups.DeleteAsync(request.GroupId, cancellationToken))
        {
            return Result.Failure(GroupErrors.NotFound("Navedena grupa ne postoji."));
        }

        return Result.Success();
    }
}
