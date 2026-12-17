using Domain.Results;

namespace Domain.Assignments;

public sealed class Assignment
{
    public Guid Id { get; }
    public Guid CourseOfferingId { get; }
    public string Title { get; }
    public DescriptionRevision CurrentDescription { get; private set; }
    public string? Description => CurrentDescription.Text;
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
        CurrentDescription = new DescriptionRevision(description, null);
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

    public Result<Assignment> ReviseDraft(string? title, string? description, string? instructions,
        DateTimeOffset? deadline, DateTimeOffset now)
    {
        if (Status != AssignmentStatus.Draft)
            return Result<Assignment>.Failure(new("AssignmentDraftNotFound", "Nacrt nije dostupan."));

        var revised = CreateDraft(Id, CourseOfferingId, title, description, instructions, deadline);
        if (revised.IsSuccess)
            revised.Value.CurrentDescription = RevisedDescription(description, now);

        return revised;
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
        return Status is AssignmentStatus.Published or AssignmentStatus.Closed;
    }

    public Result Close()
    {
        if (Status != AssignmentStatus.Published)
            return Result.Failure(new("AssignmentCannotClose", "Samo objavljen zadatak može da se zatvori."));

        Status = AssignmentStatus.Closed;
        return Result.Success();
    }

    public Result ChangeDescription(string? description, DateTimeOffset now)
    {
        if (Status is not (AssignmentStatus.Draft or AssignmentStatus.Published))
            return Result.Failure(new("AssignmentDescriptionLocked", "Opis može da se menja samo u nacrtu ili nakon objave."));

        if (Status == AssignmentStatus.Published && string.IsNullOrWhiteSpace(description))
            return Result.Failure(new("MissingAssignmentDescription", "Objavljen zadatak mora imati opis."));

        CurrentDescription = RevisedDescription(description, now);
        return Result.Success();
    }

    private DescriptionRevision RevisedDescription(string? text, DateTimeOffset now)
    {
        var current = CurrentDescription;
        return string.Equals(current.Text, text, StringComparison.Ordinal)
            ? current
            : new DescriptionRevision(text, now);
    }

    public sealed record DescriptionRevision(string? Text, DateTimeOffset? EditedAt);

    public string? Publish()
    {
        var error = GetPublicationError();
        if (error is not null)
            return error;

        Status = AssignmentStatus.Published;
        return null;
    }
}
