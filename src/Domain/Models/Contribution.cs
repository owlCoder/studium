using Domain.Enums;
using Domain.Common;

namespace Domain.Models;

public class Contribution
{
    // Interni ID (dogovor tima): Guid se generiše pri kreiranju, pozivalac ga ne zadaje.
    public Guid Id { get; } = Guid.NewGuid();
    public Guid IdTask { get; set; } = Guid.Empty;
    public Guid AuthorId { get; private set; } = Guid.Empty;
    public Guid PhaseId { get; set; } = Guid.Empty;
    public ContributionStatus Status { get; private set; } = ContributionStatus.Podnet;
    public bool IsWithdrawn { get; private set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime ChangedAt { get; set; } = DateTime.Now;

    private readonly List<ContributionRevision> _revisions = new();
    public IReadOnlyList<ContributionRevision> Revisions => _revisions;
    public ContributionRevision CurrentRevision => _revisions.Last();

    public Contribution(Guid idTask, Guid authorId, Guid phaseId, string description, IEnumerable<Evidence> evidenceItems)
    {
        IdTask = idTask;
        AuthorId = authorId;
        PhaseId = phaseId;
        Status = ContributionStatus.Podnet;
        CreatedAt = DateTime.Now;
        ChangedAt = CreatedAt;
        _revisions.Add(new ContributionRevision(Id, 1, authorId, description, evidenceItems));
    }

    public static Result<Contribution> Create(Guid idTask, Guid authorId, Guid phaseId, string description, IEnumerable<Evidence>? evidenceItems)
    {
        if (idTask == Guid.Empty)
            return Result<Contribution>.Failure(ContributionCreateErrors.TaskRequired);

        if (authorId == Guid.Empty)
            return Result<Contribution>.Failure(ContributionCreateErrors.AuthorRequired);

        if (phaseId == Guid.Empty)
            return Result<Contribution>.Failure(ContributionCreateErrors.PhaseRequired);

        if (string.IsNullOrWhiteSpace(description))
            return Result<Contribution>.Failure(ContributionCreateErrors.DescriptionRequired);

        List<Evidence> items = evidenceItems?.ToList() ?? new List<Evidence>();

        foreach (Evidence? evidence in items)
        {
            if (evidence is null)
                return Result<Contribution>.Failure(ContributionCreateErrors.EvidenceEmpty);

            if (!evidence.IsValid(out string errorCode))
                return Result<Contribution>.Failure(errorCode);
        }

        return Result<Contribution>.Success(
            new Contribution(idTask, authorId, phaseId, description.Trim(), items));
    }

    private bool IsInStatus(ContributionStatus expected, string message, out string error)
    {
        if (IsWithdrawn)
        {
            error = "Povučen doprinos se ne može pregledati.";
            return false;
        }

        bool matches = Status == expected;
        error = matches ? string.Empty : message;
        return matches;
    }

    private void ChangeStatus(ContributionStatus newStatus)
    {
        Status = newStatus;
        ChangedAt = DateTime.Now;
    }

    public bool Confirm(Guid reviewerId, string reviewerNote, out string error)
    {
        if (!IsInStatus(ContributionStatus.Podnet, "Samo podnet doprinos može biti potvrđen!", out error))
            return false;

        if (!CurrentRevision.SetReviewerNote(reviewerId, reviewerNote, out error))
            return false;

        ChangeStatus(ContributionStatus.Potvrdjen);
        return true;
    }

    public bool ReturnForSupplement(Guid reviewerId, string reviewerNote, out string error)
    {
        if (!IsInStatus(ContributionStatus.Podnet, "Samo podnet doprinos može biti vraćen na dopunu!", out error))
            return false;

        if (!CurrentRevision.SetReviewerNote(reviewerId, reviewerNote, out error))
            return false;

        ChangeStatus(ContributionStatus.VracenNaDopunu);
        return true;
    }

    public bool Supplement(Guid editorId, string newDescription, IEnumerable<Evidence> evidenceItems, out string error)
    {

        if (IsWithdrawn)
        {
            error = "Povučen doprinos se ne može dopuniti.";
            return false;
        }


        if (editorId != AuthorId)
        {
            error = "Samo autor moze da dopuni svoj doprinos!";
            return false;
        }

        if(Status != ContributionStatus.VracenNaDopunu)
        {
            error = "Doprinos se može dopuniti samo kada je vraćen na dopunu!";
            return false;
        }

        int next = _revisions.Count + 1;
        ContributionRevision revision = new ContributionRevision(Id, next, editorId, newDescription, evidenceItems);

        if (!revision.IsValid(out error))
        {
            return false;
        }

        foreach (var evidence in revision.EvidenceItems)
        {
            if (evidence is null)
            {
                error = ContributionCreateErrors.EvidenceEmpty;
                return false;
            }

            if (!evidence.IsValid(out error))
                return false;
        }

        _revisions.Add(revision);
        Status = ContributionStatus.Podnet;
        ChangedAt = DateTime.Now;
        return true;
    }


    public bool Withdraw(Guid authorId, out string error)
    {
        if (authorId == Guid.Empty || authorId != AuthorId)
        {
            error = "Samo autor može da povuče doprinos.";
            return false;
        }

        if (IsWithdrawn)
        {
            error = "Doprinos je već povučen.";
            return false;
        }

        IsWithdrawn = true;
        ChangedAt = DateTime.Now;
        error = string.Empty;
        return true;
    }
}
