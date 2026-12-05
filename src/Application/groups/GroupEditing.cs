namespace Application.Groups;

public record UpdateGroupCommand(Guid GroupId, string Name);

public class UpdateGroupHandler
{
    private readonly IGroupRepository _groups;

    public UpdateGroupHandler(IGroupRepository groups)
    {
        _groups = groups ?? throw new ArgumentNullException(nameof(groups));
    }

    public async Task<Domain.Entities.Group> Handle(
        UpdateGroupCommand request,
        CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.GroupId == Guid.Empty) throw new ArgumentException("ID grupe ne moze biti prazan!");

        var group = await _groups.GetByIdAsync(request.GroupId, cancellationToken);
        if (group == null)
        {
            throw new KeyNotFoundException("Navedena grupa ne postoji.");
        }

        group.Rename(request.Name);

        if (!await _groups.UpdateAsync(group, cancellationToken))
        {
            throw new KeyNotFoundException("Navedena grupa ne postoji.");
        }

        return group;
    }
}

public record DeleteGroupCommand(Guid GroupId);

public class DeleteGroupHandler
{
    private readonly IGroupRepository _groups;
    private readonly IGroupMembershipRepository _memberships;

    public DeleteGroupHandler(IGroupRepository groups, IGroupMembershipRepository memberships)
    {
        _groups = groups ?? throw new ArgumentNullException(nameof(groups));
        _memberships = memberships ?? throw new ArgumentNullException(nameof(memberships));
    }

    public async Task Handle(
        DeleteGroupCommand request,
        CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.GroupId == Guid.Empty) throw new ArgumentException("ID grupe ne moze biti prazan!");

        var group = await _groups.GetByIdAsync(request.GroupId, cancellationToken);
        if (group == null)
        {
            throw new KeyNotFoundException("Navedena grupa ne postoji.");
        }

        var memberships = await _memberships.GetByGroupIdAsync(request.GroupId, cancellationToken);
        var activeCount = memberships.Count(m => m.IsActive);

        if (activeCount > 0)
        {
            throw new InvalidOperationException(
                $"Grupa ima aktivnih clanstava ({activeCount}) i ne moze se obrisati.");
        }

        if (!await _groups.DeleteAsync(request.GroupId, cancellationToken))
        {
            throw new KeyNotFoundException("Navedena grupa ne postoji.");
        }
    }
}