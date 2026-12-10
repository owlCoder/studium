namespace Application.Contributions;

// DTO su obične klase sa praznim konstruktorom (kao ugovori u referentnom projektu Logger-Bloger),
// pa neuspeh (Result.Failure) može da vrati bezbedan prazan objekat umesto null.
// Konstruktor sa parametrima služi samo za pravljenje popunjenog objekta.

public sealed class EvidenceDto
{
    public EvidenceDto() { }

    public EvidenceDto(Guid id, string kind, string value, DateTime addedAt)
    {
        Id = id;
        Kind = kind;
        Value = value;
        AddedAt = addedAt;
    }

    public Guid Id { get; set; } = Guid.Empty;
    public string Kind { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; }
}

public sealed class ContributionRevisionDto
{
    public ContributionRevisionDto() { }

    public ContributionRevisionDto(
        int revisionNumber,
        string description,
        DateTime createdAt,
        string reviewerNote,
        IReadOnlyList<EvidenceDto> evidence)
    {
        RevisionNumber = revisionNumber;
        Description = description;
        CreatedAt = createdAt;
        ReviewerNote = reviewerNote;
        Evidence = evidence;
    }

    public int RevisionNumber { get; set; }
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string ReviewerNote { get; set; } = string.Empty;
    public IReadOnlyList<EvidenceDto> Evidence { get; set; } = Array.Empty<EvidenceDto>();
}

public sealed class ContributionSummaryDto
{
    public ContributionSummaryDto() { }

    public ContributionSummaryDto(
        Guid id,
        Guid idTask,
        Guid authorId,
        Guid phaseId,
        string status,
        DateTime createdAt,
        DateTime lastChangedAt)
    {
        Id = id;
        IdTask = idTask;
        AuthorId = authorId;
        PhaseId = phaseId;
        Status = status;
        CreatedAt = createdAt;
        LastChangedAt = lastChangedAt;
    }

    public Guid Id { get; set; } = Guid.Empty;
    public Guid IdTask { get; set; } = Guid.Empty;
    public Guid AuthorId { get; set; } = Guid.Empty;
    public Guid PhaseId { get; set; } = Guid.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastChangedAt { get; set; }
}

public sealed class ContributionDetailsDto
{
    public ContributionDetailsDto() { }

    public ContributionDetailsDto(
        Guid id,
        Guid idTask,
        Guid authorId,
        Guid phaseId,
        string status,
        DateTime createdAt,
        DateTime lastChangedAt,
        ContributionRevisionDto currentRevision,
        IReadOnlyList<ContributionRevisionDto> history)
    {
        Id = id;
        IdTask = idTask;
        AuthorId = authorId;
        PhaseId = phaseId;
        Status = status;
        CreatedAt = createdAt;
        LastChangedAt = lastChangedAt;
        CurrentRevision = currentRevision;
        History = history;
    }

    public Guid Id { get; set; } = Guid.Empty;
    public Guid IdTask { get; set; } = Guid.Empty;
    public Guid AuthorId { get; set; } = Guid.Empty;
    public Guid PhaseId { get; set; } = Guid.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime LastChangedAt { get; set; }
    public ContributionRevisionDto CurrentRevision { get; set; } = new();
    public IReadOnlyList<ContributionRevisionDto> History { get; set; } = Array.Empty<ContributionRevisionDto>();
}
