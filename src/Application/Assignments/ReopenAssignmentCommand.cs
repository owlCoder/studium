namespace Application.Assignments;

public sealed record ReopenAssignmentCommand(Guid AssignmentId, DateTimeOffset NewDeadline);
