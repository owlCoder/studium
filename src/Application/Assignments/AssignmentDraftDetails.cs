using Domain.Assignments;

namespace Application.Assignments;

public sealed record UpdateAssignmentDraftCommand(
    string? Title, string? Description, string? Instructions, DateTimeOffset? Deadline);

// DTO ne izlaže promenljivi domenski objekat iz memorijskog skladišta.
public sealed record AssignmentDraftDetails(
    Guid Id, Guid CourseOfferingId, string Title, string? Description,
    string? Instructions, DateTimeOffset? Deadline, AssignmentStatus Status)
{
    public static AssignmentDraftDetails From(Assignment assignment) => new(
        assignment.Id, assignment.CourseOfferingId, assignment.Title, assignment.Description,
        assignment.Instructions, assignment.Deadline, assignment.Status);
}
