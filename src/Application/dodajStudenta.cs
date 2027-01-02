using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Application.Groups;

public record AddStudentToGroupCommand(Guid GroupId, Guid StudentId, DateTime StartDate);

public interface IGroupMembershipRepository
{
    /// <summary>Dodaje članstvo; ako student već ima aktivno članstvo u grupi, vraća grešku (bez izuzetka).</summary>
    Task<Result> AddAsync(Domain.Entities.GroupMembership membership, CancellationToken cancellationToken);
    Task<Domain.Entities.GroupMembership?> GetActiveAsync(Guid groupId, Guid studentId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Domain.Entities.GroupMembership>> GetActiveByStudentIdAsync(Guid studentId, CancellationToken cancellationToken);
    Task SaveChangesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Domain.Entities.GroupMembership>> GetByGroupIdAsync(Guid groupId, CancellationToken cancellationToken);
    Task<IReadOnlyList<Domain.Entities.GroupMembership>> GetByStudentIdAsync(Guid studentId, CancellationToken cancellationToken);

    /// <summary>Završava članstvo u izvornoj grupi i otvara novo; pri grešci ništa se ne menja.</summary>
    Task<Result> MoveAsync(
        Guid fromGroupId,
        Guid studentId,
        DateTime endDate,
        Domain.Entities.GroupMembership newMembership,
        CancellationToken cancellationToken);
}

public interface IGroupLookup
{
    Task<bool> ExistsAsync(Guid groupId, CancellationToken cancellationToken);
    Task<Domain.Entities.Group?> GetByIdAsync(Guid groupId, CancellationToken cancellationToken);
}

public interface IStudentLookup
{
    Task<bool> IsActiveAsync(Guid studentId, CancellationToken cancellationToken);
}

public class AddStudentToGroupHandler
{
    private readonly IGroupMembershipRepository _repository;
    private readonly IGroupLookup? _groupLookup;
    private readonly IStudentLookup? _studentLookup;

    public AddStudentToGroupHandler(
        IGroupMembershipRepository repository,
        IGroupLookup? groupLookup = null,
        IStudentLookup? studentLookup = null)
    {
        _repository = repository;
        _groupLookup = groupLookup;
        _studentLookup = studentLookup;
    }

    public async Task<Result> Handle(AddStudentToGroupCommand request, CancellationToken cancellationToken = default)
    {
        if (request == null) return Result.Failure(GroupErrors.Invalid("Zahtev ne moze biti prazan!"));
        if (request.GroupId == Guid.Empty) return Result.Failure(GroupErrors.Invalid("ID grupe ne moze biti prazan!"));
        if (request.StudentId == Guid.Empty) return Result.Failure(GroupErrors.Invalid("ID studenta ne moze biti prazan!"));
        if (request.StartDate == default) return Result.Failure(GroupErrors.Invalid("Datum pocetka clanstva mora biti validan!"));

        var targetGroup = await _groupLookup.GetByIdAsync(request.GroupId, cancellationToken);
        if (targetGroup == null)
        {
            var exists = await _groupLookup.ExistsAsync(request.GroupId, cancellationToken);
            if (!exists) return Result.Failure(GroupErrors.NotFound("Navedena grupa ne postoji."));

            targetGroup = new Domain.Entities.Group { Id = request.GroupId };
        }

        var studentActive = await _studentLookup.IsActiveAsync(request.StudentId, cancellationToken);
        if (!studentActive)
        {
            return Result.Failure(GroupErrors.Conflict("Student ne postoji ili nije aktivan."));
        }

        var activeMemberships = await _repository.GetActiveByStudentIdAsync(request.StudentId, cancellationToken);

        foreach (var membership in activeMemberships)
        {
            if (membership.GroupId == request.GroupId)
            {
                return Result.Failure(GroupErrors.Conflict("Student je vec u ovoj grupi."));
            }

            var existingGroup = await _groupLookup.GetByIdAsync(membership.GroupId, cancellationToken);
            if (existingGroup != null)
            {
                if (targetGroup.CourseId != Guid.Empty && existingGroup.CourseId != targetGroup.CourseId)
                {
                    return Result.Failure(GroupErrors.Conflict("Student ne moze pripadati grupama razlicitih izvodjenja."));
                }

                if (existingGroup.Type == targetGroup.Type)
                {
                    return Result.Failure(GroupErrors.Conflict("Student vec ima aktivno clanstvo iste vrste."));
                }
            }
        }

        var membershipEntity = new Domain.Entities.GroupMembership
        {
            Id = Guid.NewGuid(),
            GroupId = request.GroupId,
            StudentId = request.StudentId,
            StartDate = request.StartDate
        };

        // Repozitorijum ponovo proverava duplikat pod katancem, pa istovremeni zahtevi ne mogu da prodju oba.
        var added = await _repository.AddAsync(membershipEntity, cancellationToken);
        if (!added.IsSuccess)
        {
            return added;
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
