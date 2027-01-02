using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Application.Groups;

/* ---------- Priča KG: pregled spiskova studenata po grupama ----------
 * Za svaku grupu vraća njene članove sa podatkom o važenju članstva (aktivno / završeno,
 * datum početka i završetka). U repozitorijumu ne postoji izvor imena studenata (to je posao
 * drugog zahteva), pa se studenti identifikuju samo svojim ID-jem.
 * ------------------------------------------------------------------- */

public record GroupRosterEntry(Guid StudentId, DateTime StartDate, DateTime? EndDate, bool IsActive);

public record GroupRoster(Guid GroupId, string GroupName, IReadOnlyList<GroupRosterEntry> Students);

public class GetGroupRosterHandler
{
    private readonly IGroupRepository _groups;
    private readonly IGroupMembershipRepository _memberships;

    public GetGroupRosterHandler(IGroupRepository groups, IGroupMembershipRepository memberships)
    {
        _groups = groups;
        _memberships = memberships;
    }

    public async Task<Result<GroupRoster>> HandleAsync(
        Guid groupId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        if (groupId == Guid.Empty)
        {
            return Result<GroupRoster>.Failure(GroupErrors.Invalid("ID grupe ne moze biti prazan!"));
        }

        var group = await _groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
        {
            return Result<GroupRoster>.Failure(GroupErrors.NotFound("Navedena grupa ne postoji."));
        }

        return Result<GroupRoster>.Success(await BuildAsync(group, activeOnly, cancellationToken));
    }

    /// <summary>Spiskovi svih grupa jednog izvođenja (po jedan za svaku grupu).</summary>
    public async Task<Result<IReadOnlyList<GroupRoster>>> HandleByCourseAsync(
        Guid courseId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        if (courseId == Guid.Empty)
        {
            return Result<IReadOnlyList<GroupRoster>>.Failure(GroupErrors.Invalid("ID izvodjenja ne moze biti prazan!"));
        }

        var groups = await _groups.ListByCourseAsync(courseId, cancellationToken);
        var rosters = new List<GroupRoster>();

        foreach (var group in groups)
        {
            rosters.Add(await BuildAsync(group, activeOnly, cancellationToken));
        }

        return Result<IReadOnlyList<GroupRoster>>.Success(rosters);
    }

    private async Task<GroupRoster> BuildAsync(
        Domain.Entities.Group group,
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        var memberships = await _memberships.GetByGroupIdAsync(group.Id, cancellationToken);

        var entries = memberships
            .Where(m => !activeOnly || m.IsActive)
            .OrderBy(m => m.IsActive ? 0 : 1)
            .ThenBy(m => m.StartDate)
            .Select(m => new GroupRosterEntry(m.StudentId, m.StartDate, m.EndDate, m.IsActive))
            .ToList();

        return new GroupRoster(group.Id, group.Name, entries);
    }
}
