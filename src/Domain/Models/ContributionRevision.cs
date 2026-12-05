namespace Domain.Models;

public class ContributionRevision
{
    // ID doprinosa kome verzija pripada (isto značenje kao ranije, samo tip je Guid).
    public Guid Id { get; private set; } = Guid.Empty;
    public int RevisionNumber { get; private set; } = 0;
    public Guid AuthorId { get; private set; } = Guid.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; } = DateTime.Now;
    public string ReviewerNote { get; private set; } = string.Empty;
    public Guid? ChangedBy { get; private set; }
    public DateTime? ChangedAt { get; private set; }

    private readonly List<Evidence> _evidenceItems = new();
    public IReadOnlyList<Evidence> EvidenceItems => _evidenceItems;

    public ContributionRevision(Guid id, int revisionNumber, Guid authorId, string description, IEnumerable<Evidence> evidenceItems)
    {
        Id = id;
        RevisionNumber = revisionNumber;
        AuthorId = authorId;
        Description = description ?? string.Empty;
        CreatedAt = DateTime.Now;

        if (evidenceItems != null)
        {
            _evidenceItems.AddRange(evidenceItems);
        }
    }

    public bool IsValid(out string error)
    {
        if(string.IsNullOrWhiteSpace(Description))
        {
            error = "Opis urađenog posla je obavezan.";
            return false;
        }

        error = string.Empty;
        return true;
    }

    public void MarkReviewed(Guid reviewerId)
    {
        ChangedBy = reviewerId;
        ChangedAt = DateTime.Now;
    }

    public bool SetReviewerNote(Guid reviewerId, string note, out string error)
    {
        if(string.IsNullOrWhiteSpace(note))
        {
            error = "Napomena nastavnika je obavezna.";
            return false;
        }

        ReviewerNote = note;
        MarkReviewed(reviewerId);
        error = string.Empty;
        return true;
    }
}
