namespace Domain.Assignments;

public sealed class Assignment
{
    public Guid Id { get; }
    public Guid CourseOfferingId { get; }
    public string Title { get; }
    public string? Description { get; }
    public string? Instructions { get; }
    public DateTimeOffset? Deadline { get; private set; }
    public AssignmentStatus Status { get; private set; } = AssignmentStatus.Draft;

    private Assignment(
        Guid id,
        Guid courseOfferingId,
        string title,
        string? description,
        string? instructions,
        DateTimeOffset? deadline,
        AssignmentStatus status = AssignmentStatus.Draft)
    {
        Id = id;
        CourseOfferingId = courseOfferingId;
        Title = title;
        Description = description;
        Instructions = instructions;
        Deadline = deadline;
        Status = status;
    }

    public static Assignment CreateDraft(
        Guid id,
        Guid courseOfferingId,
        string title,
        string? description,
        string? instructions,
        DateTimeOffset? deadline)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Identifikator zadatka je obavezan.", nameof(id));
        if (courseOfferingId == Guid.Empty)
            throw new ArgumentException("Izvođenje predmeta je obavezno.", nameof(courseOfferingId));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Naziv zadatka je obavezan.", nameof(title));

        return new Assignment(id, courseOfferingId, title, description, instructions, deadline);
    }

    public static Assignment CreateClosed(
        Guid id,
        Guid courseOfferingId,
        string title,
        string description,
        string instructions,
        DateTimeOffset deadline)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("Identifikator zadatka je obavezan.", nameof(id));
        if (courseOfferingId == Guid.Empty)
            throw new ArgumentException("Izvođenje predmeta je obavezno.", nameof(courseOfferingId));
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Naziv zadatka je obavezan.", nameof(title));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("Opis zadatka je obavezan.", nameof(description));
        if (string.IsNullOrWhiteSpace(instructions))
            throw new ArgumentException("Uputstvo zadatka je obavezno.", nameof(instructions));

        return new Assignment(
            id,
            courseOfferingId,
            title,
            description,
            instructions,
            deadline,
            AssignmentStatus.Closed);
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
        return Status == AssignmentStatus.Published;
    }

    public string? Publish()
    {
        var error = GetPublicationError();
        if (error is not null)
            return error;

        Status = AssignmentStatus.Published;
        return null;
    }

    public string? GetReopenError(DateTimeOffset newDeadline, DateTimeOffset now)
    {
        if (Status != AssignmentStatus.Closed)
            return "Ponovno otvaranje prijema dozvoljeno je samo za zatvoren zadatak.";

        if (newDeadline <= now)
            return "Novi rok za predaju mora biti u budućnosti.";

        return null;
    }

    public string? Reopen(DateTimeOffset newDeadline, DateTimeOffset now)
    {
        var error = GetReopenError(newDeadline, now);
        if (error is not null)
            return error;

        Deadline = newDeadline;
        Status = AssignmentStatus.Published;
        return null;
    }
}
