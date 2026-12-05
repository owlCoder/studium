namespace Application.Contributions;

public record EvidenceDto(Guid Id, string Kind, string Value, DateTime AddedAt);

public record ContributionRevisionDto(
    int RevisionNumber,
    string Description,
    DateTime CreatedAt,
    string ReviewerNote,
    IReadOnlyList<EvidenceDto> Evidence);

public record ContributionSummaryDto(
    Guid Id,
    Guid IdTask,
    Guid AuthorId,
    Guid PhaseId,
    string Status,
    DateTime CreatedAt,
    DateTime LastChangedAt);

public record ContributionDetailsDto(
    Guid Id,
    Guid IdTask,
    Guid AuthorId,
    Guid PhaseId,
    string Status,
    DateTime CreatedAt,
    DateTime LastChangedAt,
    ContributionRevisionDto CurrentRevision,
    IReadOnlyList<ContributionRevisionDto> History);
