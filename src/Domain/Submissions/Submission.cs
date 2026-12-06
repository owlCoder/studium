using Domain.Results;

namespace Domain.Submissions;

/// <summary>
/// Predaja individualnog rada (ST-012) kao tekst, prilozi ili oboje.
/// </summary>
public sealed class Submission
{
    public Guid Id { get; }
    public Guid AssignmentId { get; }
    public Guid StudentId { get; }
    public string Text { get; }
    public IReadOnlyList<Attachment> Attachments { get; }
    public DateTimeOffset SubmittedAt { get; }

    private Submission(Guid id, Guid assignmentId, Guid studentId, string text,
        IReadOnlyList<Attachment> attachments, DateTimeOffset submittedAt)
    {
        Id = id;
        AssignmentId = assignmentId;
        StudentId = studentId;
        Text = text;
        Attachments = attachments;
        SubmittedAt = submittedAt;
    }

    public static Result<Submission> Create(Guid id, Guid assignmentId, Guid studentId, string? text,
        IReadOnlyList<Attachment>? attachments, DateTimeOffset submittedAt)
    {
        if (id == Guid.Empty)
            return Result<Submission>.Failure(new("InvalidSubmissionId", "Identifikator predaje mora biti zadat."));
        if (assignmentId == Guid.Empty)
            return Result<Submission>.Failure(new("InvalidAssignmentId", "Zadatak mora biti zadat."));
        if (studentId == Guid.Empty)
            return Result<Submission>.Failure(new("InvalidStudentId", "Student mora biti zadat."));

        var normalizedText = text?.Trim() ?? string.Empty;
        var files = attachments?.ToArray() ?? Array.Empty<Attachment>();
        if (files.Any(file => file is null))
            return Result<Submission>.Failure(new("InvalidAttachment", "Prilog mora biti zadat."));
        if (normalizedText.Length == 0 && files.Length == 0)
            return Result<Submission>.Failure(new("EmptySubmission", "Predaja mora sadržati tekst ili bar jedan prilog."));

        return Result<Submission>.Success(
            new Submission(id, assignmentId, studentId, normalizedText, Array.AsReadOnly(files), submittedAt));
    }
}
