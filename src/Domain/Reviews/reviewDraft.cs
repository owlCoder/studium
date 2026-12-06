namespace Studium.Domain.Reviews;

public class ReviewDraft
{
    /// <summary>Ishod koji traži doradu; ovaj model ne čuva novi rok, pa ga ne sme objaviti.</summary>
    public const string NeedsRevisionOutcome = "NeedsRevision";

    public Guid Id { get; private set; }
    public Guid SubmissionId { get; private set; }
    public Guid TeacherId { get; private set; }
    public string Comment { get; private set; }
    public string Outcome { get; private set; } // npr. "Approved", "Rejected", "NeedsRevision"
    public bool IsPublished { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public ReviewDraft(Guid id, Guid submissionId, Guid teacherId, string comment, string outcome)
    {
        if (submissionId == Guid.Empty)
            throw new ArgumentException("Pregled mora biti vezan za konkretnu predaju.", nameof(submissionId));

        Id = id;
        SubmissionId = submissionId;
        TeacherId = teacherId;
        Comment = comment;
        Outcome = outcome;
        IsPublished = false;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateDraft(string newComment, string newOutcome)
    {
        if (IsPublished)
        {
            throw new InvalidOperationException("Nije moguće izmeniti već objavljeni pregled.");
        }

        // Provera pre bilo kakve izmene: neuspela izmena čuva postojeći nacrt.
        if (string.IsNullOrWhiteSpace(newComment))
        {
            throw new ArgumentException("Komentar pregleda ne sme biti prazan.", nameof(newComment));
        }

        Comment = newComment;
        Outcome = newOutcome;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Publish()
    {
        // Dorada se objavljuje samo uz novi rok (PregledRada.Objavi); ovaj model rok ne čuva.
        if (Outcome == NeedsRevisionOutcome)
        {
            throw new InvalidOperationException("Dorada se objavljuje samo uz novi rok (PregledRada).");
        }

        IsPublished = true;
        UpdatedAt = DateTime.UtcNow;
    }
}
