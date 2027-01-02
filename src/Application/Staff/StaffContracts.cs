using Application.Access;
using Domain.Staff;

namespace Application.Staff;

public sealed record AddCollaboratorCommand(Guid ActorId, Guid OfferingId, Guid UserId, Responsibility Responsibility);

public sealed record RemoveCollaboratorCommand(Guid ActorId, Guid OfferingId, Guid UserId);

public sealed record ListStaffQuery(Guid ActorId, Guid OfferingId);
public sealed record AssignResponsibleTeacherCommand(UserContext RequestedBy, Guid OfferingId, Guid UserId);

public sealed record ReplaceResponsibleTeacherCommand(
    UserContext RequestedBy, Guid OfferingId, Guid CurrentUserId, Guid NewUserId);

// Bez lozinke i hash-a (spec 4.2)
public sealed record StaffMemberDto(
    Guid UserId,
    string Username,
    string FirstName,
    string LastName,
    Responsibility Responsibility);
