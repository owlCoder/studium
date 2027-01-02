using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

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
        _memberships = memberships;
        _groupLookup = groupLookup;
        _studentLookup = studentLookup;
    }

    public async Task<Result> Handle(MoveStudentToGroupCommand request, CancellationToken cancellationToken = default)
    {
        if (request == null) return Result.Failure(GroupErrors.Invalid("Zahtev ne moze biti prazan!"));
        if (request.StudentId == Guid.Empty) return Result.Failure(GroupErrors.Invalid("ID studenta ne moze biti prazan!"));
        if (request.FromGroupId == Guid.Empty) return Result.Failure(GroupErrors.Invalid("ID izvorne grupe ne moze biti prazan!"));
        if (request.ToGroupId == Guid.Empty) return Result.Failure(GroupErrors.Invalid("ID ciljne grupe ne moze biti prazan!"));
        if (request.EffectiveDate == default) return Result.Failure(GroupErrors.Invalid("Datum promene grupe mora biti validan!"));

        if (request.FromGroupId == request.ToGroupId)
        {
            return Result.Failure(GroupErrors.Invalid("Izvorna i ciljna grupa moraju biti razlicite."));
        }

        var sourceGroup = await _groupLookup.GetByIdAsync(request.FromGroupId, cancellationToken);
        if (sourceGroup == null)
        {
            return Result.Failure(GroupErrors.NotFound("Izvorna grupa ne postoji."));
        }

        var targetGroup = await _groupLookup.GetByIdAsync(request.ToGroupId, cancellationToken);
        if (targetGroup == null)
        {
            return Result.Failure(GroupErrors.NotFound("Ciljna grupa ne postoji."));
        }

        if (sourceGroup.CourseId != targetGroup.CourseId)
        {
            return Result.Failure(GroupErrors.Conflict("Promena grupe je moguca samo unutar istog izvodjenja predmeta."));
        }

        if (!await _studentLookup.IsActiveAsync(request.StudentId, cancellationToken))
        {
            return Result.Failure(GroupErrors.Conflict("Student ne postoji ili nije aktivan."));
        }

        var activeMemberships = await _memberships.GetActiveByStudentIdAsync(request.StudentId, cancellationToken);

        if (!activeMemberships.Any(m => m.GroupId == request.FromGroupId))
        {
            return Result.Failure(GroupErrors.NotFound("Aktivno clanstvo studenta u izvornoj grupi nije pronadjeno."));
        }

        if (activeMemberships.Any(m => m.GroupId == request.ToGroupId))
        {
            return Result.Failure(GroupErrors.Conflict("Student je vec u ciljnoj grupi."));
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
                return Result.Failure(GroupErrors.Conflict("Student ne moze pripadati grupama razlicitih izvodjenja."));
            }

            if (otherGroup.Type == targetGroup.Type)
            {
                return Result.Failure(GroupErrors.Conflict("Student vec ima aktivno clanstvo iste vrste."));
            }
        }

        var newMembership = new Domain.Entities.GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = request.ToGroupId,
            StudentId = request.StudentId,
            StartDate = request.EffectiveDate
        };

        var moved = await _memberships.MoveAsync(
            request.FromGroupId,
            request.StudentId,
            request.EffectiveDate,
            newMembership,
            cancellationToken);

        if (!moved.IsSuccess)
        {
            return moved;
        }

        await _memberships.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
