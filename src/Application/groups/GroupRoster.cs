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
        _groups = groups ?? throw new ArgumentNullException(nameof(groups));
        _memberships = memberships ?? throw new ArgumentNullException(nameof(memberships));
    }

    public async Task<GroupRoster> HandleAsync(
        Guid groupId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        if (groupId == Guid.Empty) throw new ArgumentException("ID grupe ne moze biti prazan!");

        var group = await _groups.GetByIdAsync(groupId, cancellationToken);
        if (group == null)
        {
            throw new KeyNotFoundException("Navedena grupa ne postoji.");
        }

        return await BuildAsync(group, activeOnly, cancellationToken);
    }

    /// <summary>Spiskovi svih grupa jednog izvođenja (po jedan za svaku grupu).</summary>
    public async Task<IReadOnlyList<GroupRoster>> HandleByCourseAsync(
        Guid courseId,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        if (courseId == Guid.Empty) throw new ArgumentException("ID izvodjenja ne moze biti prazan!");

        var groups = await _groups.ListByCourseAsync(courseId, cancellationToken);
        var rosters = new List<GroupRoster>();

        foreach (var group in groups)
        {
            rosters.Add(await BuildAsync(group, activeOnly, cancellationToken));
        }

        return rosters;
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
