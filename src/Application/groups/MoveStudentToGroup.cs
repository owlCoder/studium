namespace Application.Groups;



public record MoveStudentToGroupCommand(Guid StudentId, Guid FromGroupId, Guid ToGroupId, DateTime EffectiveDate);

public class MoveStudentToGroupHandler
{
    private readonly IGroupMembershipRepository _memberships;
    private readonly IGroupLookup _groupLookup;
    private readonly IStudentLookup _studentLookup;

    public MoveStudentToGroupHandler(
        IGroupMembershipRepository memberships,
        IGroupLookup groupLookup,
        IStudentLookup studentLookup)
    {
        _memberships = memberships ?? throw new ArgumentNullException(nameof(memberships));
        _groupLookup = groupLookup ?? throw new ArgumentNullException(nameof(groupLookup));
        _studentLookup = studentLookup ?? throw new ArgumentNullException(nameof(studentLookup));
    }

    public async Task Handle(MoveStudentToGroupCommand request, CancellationToken cancellationToken = default)
    {
        if (request == null) throw new ArgumentNullException(nameof(request));
        if (request.StudentId == Guid.Empty) throw new ArgumentException("ID studenta ne moze biti prazan!");
        if (request.FromGroupId == Guid.Empty) throw new ArgumentException("ID izvorne grupe ne moze biti prazan!");
        if (request.ToGroupId == Guid.Empty) throw new ArgumentException("ID ciljne grupe ne moze biti prazan!");
        if (request.EffectiveDate == default) throw new ArgumentException("Datum promene grupe mora biti validan!");

        if (request.FromGroupId == request.ToGroupId)
        {
            throw new ArgumentException("Izvorna i ciljna grupa moraju biti razlicite.");
        }

        var sourceGroup = await _groupLookup.GetByIdAsync(request.FromGroupId, cancellationToken);
        if (sourceGroup == null)
        {
            throw new KeyNotFoundException("Izvorna grupa ne postoji.");
        }

        var targetGroup = await _groupLookup.GetByIdAsync(request.ToGroupId, cancellationToken);
        if (targetGroup == null)
        {
            throw new KeyNotFoundException("Ciljna grupa ne postoji.");
        }

        
        if (sourceGroup.CourseId != targetGroup.CourseId)
        {
            throw new InvalidOperationException("Promena grupe je moguca samo unutar istog izvodjenja predmeta.");
        }

        if (!await _studentLookup.IsActiveAsync(request.StudentId, cancellationToken))
        {
            throw new InvalidOperationException("Student ne postoji ili nije aktivan.");
        }

        var activeMemberships = await _memberships.GetActiveByStudentIdAsync(request.StudentId, cancellationToken);

        if (!activeMemberships.Any(m => m.GroupId == request.FromGroupId))
        {
            throw new KeyNotFoundException("Aktivno clanstvo studenta u izvornoj grupi nije pronadjeno.");
        }

        if (activeMemberships.Any(m => m.GroupId == request.ToGroupId))
        {
            throw new InvalidOperationException("Student je vec u ciljnoj grupi.");
        }

        
        foreach (var membership in activeMemberships.Where(m => m.GroupId != request.FromGroupId))
        {
            var otherGroup = await _groupLookup.GetByIdAsync(membership.GroupId, cancellationToken);
            if (otherGroup == null)
            {
                continue;
            }

            if (targetGroup.CourseId != Guid.Empty && otherGroup.CourseId != targetGroup.CourseId)
            {
                throw new InvalidOperationException("Student ne moze pripadati grupama razlicitih izvodjenja.");
            }

            if (otherGroup.Type == targetGroup.Type)
            {
                throw new InvalidOperationException("Student vec ima aktivno clanstvo iste vrste.");
            }
        }

        var newMembership = new Domain.Entities.GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = request.ToGroupId,
            StudentId = request.StudentId,
            StartDate = request.EffectiveDate
        };

        
        await _memberships.MoveAsync(
            request.FromGroupId,
            request.StudentId,
            request.EffectiveDate,
            newMembership,
            cancellationToken);

        await _memberships.SaveChangesAsync(cancellationToken);
    }
}
