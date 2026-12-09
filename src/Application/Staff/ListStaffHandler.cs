using Application.Academic;
using Domain.Common;

namespace Application.Staff;

/// <summary>ST-005 (saradnici): pregled nastavnog osoblja izvođenja (vide ga samo članovi osoblja).</summary>
public sealed class ListStaffHandler
{
    private readonly ICourseOfferingRepository _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;
    private readonly ITeachingStaffQueries _staff;

    public ListStaffHandler(
        ICourseOfferingRepository offerings,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users,
        ITeachingStaffQueries staff)
    {
        _offerings = offerings;
        _assignments = assignments;
        _users = users;
        _staff = staff;
    }

    public async Task<Result<IReadOnlyList<StaffMemberDto>>> HandleAsync(
        ListStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query is null)
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure("Zahtev nije zadat.");
        }

        if (query.ActorId == Guid.Empty || query.OfferingId == Guid.Empty)
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure("Izvršilac i izvođenje moraju biti zadati.");
        }

        var offering = await _offerings.GetByIdAsync(query.OfferingId, cancellationToken);
        if (offering is null)
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure("Izvođenje ne postoji.");
        }

        if (!await _staff.IsStaffOnOfferingAsync(query.ActorId, query.OfferingId, cancellationToken))
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure(
                "Spisak osoblja vide samo članovi osoblja ovog izvođenja.");
        }

        var active = await _assignments.ListActiveByOfferingAsync(query.OfferingId, cancellationToken);

        var members = new List<StaffMemberDto>();
        foreach (var assignment in active)
        {
            var user = await _users.GetByIdAsync(assignment.UserId, cancellationToken);
            if (user is null)
            {
                continue;
            }

            members.Add(new StaffMemberDto(
                user.Id, user.Username, user.FirstName, user.LastName, assignment.Responsibility));
        }

        return Result<IReadOnlyList<StaffMemberDto>>.Success(members);
    }
}
