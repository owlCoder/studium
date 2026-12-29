using Domain.Results;

namespace Domain.Assignments;

public sealed class Assignment
{
    public Guid Id { get; }
    public Guid CourseOfferingId { get; }
    public string Title { get; }
    public string? Description { get; }
    public string? Instructions { get; }
    public DateTimeOffset? Deadline { get; }
    public AssignmentStatus Status { get; private set; } = AssignmentStatus.Draft;

    private Assignment(
        Guid id,
        Guid courseOfferingId,
        string title,
        string? description,
        string? instructions,
        DateTimeOffset? deadline)
    {
        Id = id;
        CourseOfferingId = courseOfferingId;
        Title = title;
        Description = description;
        Instructions = instructions;
        Deadline = deadline;
    }

    public static Result<Assignment> CreateDraft(
        Guid id,
        Guid courseOfferingId,
        string? title,
        string? description,
        string? instructions,
        DateTimeOffset? deadline)
    {
        if (id == Guid.Empty)
            return Result<Assignment>.Failure(new("InvalidAssignmentId", "Identifikator zadatka je obavezan."));

        var validation = ValidateDraftDetails(courseOfferingId, title);
        return validation.IsSuccess
            ? Result<Assignment>.Success(new Assignment(id, courseOfferingId, title!, description, instructions, deadline))
            : Result<Assignment>.Failure(validation.Error);
    }

    public static Result ValidateDraftDetails(Guid courseOfferingId, string? title)
    {
        if (courseOfferingId == Guid.Empty)
            return Result.Failure(new("InvalidCourseOfferingId", "Izvođenje predmeta je obavezno."));
        if (string.IsNullOrWhiteSpace(title))
            return Result.Failure(new("MissingAssignmentTitle", "Naziv zadatka je obavezan."));

        return Result.Success();
    }

    public IReadOnlyList<string> GetMissingPublicationFields()
    {
        return AssignmentPublication.GetMissingPublicationFields(Title, Description, Instructions, Deadline);
    }

    public string? GetPublicationError()
    {
        return AssignmentPublication.GetPublicationError(
            isDraft: Status == AssignmentStatus.Draft,
            title: Title,
            description: Description,
            instructions: Instructions,
            deadline: Deadline);
    }

    public bool IsVisibleToStudents()
    {
        return Status == AssignmentStatus.Published || Status == AssignmentStatus.Closed;
    }

    public string? Close()
    {
        if (Status != AssignmentStatus.Published)
            return "Samo objavljen zadatak može da se zatvori.";

        Status = AssignmentStatus.Closed;
        return null;
    }

    public string? Publish()
    {
        var error = GetPublicationError();
        if (error is not null)
            return error;

        Status = AssignmentStatus.Published;
        return null;
    }
}
