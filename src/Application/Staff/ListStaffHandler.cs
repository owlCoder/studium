using Application.Academic;
using Domain.Common;

namespace Application.Staff;

/// <summary>ST-005 (saradnici): pregled nastavnog osoblja izvođenja (vide ga samo članovi osoblja).</summary>
public sealed class ListStaffHandler
{
    private readonly IOfferingStatusReader _offerings;
    private readonly ITeachingAssignmentRepository _assignments;
    private readonly IUserDirectory _users;
    private readonly ITeachingStaffQueries _staff;

    public ListStaffHandler(
        IOfferingStatusReader offerings,
        ITeachingAssignmentRepository assignments,
        IUserDirectory users,
        ITeachingStaffQueries staff)
    {
        _offerings = offerings;
        _assignments = assignments;
        _users = users;
        _staff = staff;
    }

    // vraća spisak aktivnih članova osoblja izvođenja, samo ako ga traži član osoblja
    public async Task<Result<IReadOnlyList<StaffMemberDto>>> HandleAsync(
        ListStaffQuery query,
        CancellationToken cancellationToken = default)
    {
        if (query.ActorId == Guid.Empty || query.OfferingId == Guid.Empty)
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure("Izvršilac i izvođenje moraju biti zadati.");
        }

        // izvođenje tražim kroz listu, prazna lista znači da ga nema
        var statuses = await _offerings.ListStatusesAsync(new[] { query.OfferingId }, cancellationToken);
        if (statuses.Count == 0)
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure("Izvođenje ne postoji.");
        }

        // spisak sme da vidi samo član osoblja tog izvođenja
        if (!await _staff.IsStaffOnOfferingAsync(query.ActorId, query.OfferingId, cancellationToken))
        {
            return Result<IReadOnlyList<StaffMemberDto>>.Failure(
                "Spisak osoblja vide samo članovi osoblja ovog izvođenja.");
        }

        var active = await _assignments.ListActiveByOfferingAsync(query.OfferingId, cancellationToken);

        var members = new List<StaffMemberDto>();
        foreach (var assignment in active)
        {
            // ako naloga nema u imeniku, preskačem tu osobu
            var users = await _users.ListByIdAsync(assignment.UserId, cancellationToken);
            if (users.Count == 0)
            {
                continue;
            }

            var user = users[0];

            members.Add(new StaffMemberDto(
                user.Id, user.Username, user.FirstName, user.LastName, assignment.Responsibility));
        }

        return Result<IReadOnlyList<StaffMemberDto>>.Success(members);
    }
}
