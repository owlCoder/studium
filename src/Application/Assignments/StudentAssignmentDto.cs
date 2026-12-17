using Domain.Assignments;

namespace Application.Assignments;

public sealed record StudentAssignmentDto(
    Guid Id,
    string Title,
    string? Description,
    string? Instructions,
    DateTimeOffset? Deadline,
    AssignmentStatus Status,
    DateTimeOffset? DescriptionEditedAt = null);
