using Domain.Enums;
using Domain.Models;

namespace Application.Contributions;

public class ContributionQueries
{
    private const string NotAvailable = "Doprinos ne postoji ili nemate pravo pristupa.";

    private readonly IContributionReader _reader;
    private readonly IContributionOfferingReader _offerings;

    public ContributionQueries(IContributionReader reader, IContributionOfferingReader offerings)
    {
        _reader = reader;
        _offerings = offerings;
    }

    public IReadOnlyList<ContributionSummaryDto> List(ContributionViewer viewer)
    {
        IReadOnlyList<Contribution> candidates = viewer.IsTeachingStaff
            ? _reader.GetAll()
            : _reader.GetByAuthor(viewer.UserId);

        return candidates
            .Where(c => CanView(viewer, c))
            .OrderByDescending(c => c.ChangedAt)
            .Select(ToSummary)
            .ToList();
    }

    public bool TryGetDetails(ContributionViewer viewer, Guid id, out ContributionDetailsDto? result, out string error)
    {
        result = null;
        Contribution? c = _reader.GetById(id);

        // ista poruka za "ne postoji" i "nemate pravo", da se ne otkriva postojanje zapisa
        if (c is null || !CanView(viewer, c))
        {
            error = NotAvailable;
            return false;
        }

        result = ToDetails(c);
        error = string.Empty;
        return true;
    }

    // Jedino mesto gde se odlučuje ko sme da vidi doprinos:
    // autor (student) ili nastavno osoblje angažovano na izvođenju kome doprinos pripada.
    private bool CanView(ContributionViewer viewer, Contribution contribution) =>
        (viewer.UserId != Guid.Empty && contribution.AuthorId == viewer.UserId)
        || viewer.Teaches(_offerings.FindOfferingId(contribution.IdTask));

    private static string StatusText(ContributionStatus status) => status switch
    {
        ContributionStatus.Podnet => "Podnet",
        ContributionStatus.VracenNaDopunu => "Vraćen na dopunu",
        ContributionStatus.Potvrdjen => "Potvrđen",
        _ => status.ToString()
    };

    private static ContributionSummaryDto ToSummary(Contribution c) =>
        new(c.Id, c.IdTask, c.AuthorId, c.PhaseId, StatusText(c.Status), c.CreatedAt, c.ChangedAt);

    private static EvidenceDto ToEvidence(Evidence e) =>
        new(e.Id, e.IsLink ? "Veza" : "Datoteka", e.IsLink ? e.Link : e.FilePath, e.AddedAt);

    private static ContributionRevisionDto ToRevision(ContributionRevision r) =>
        new(r.RevisionNumber, r.Description, r.CreatedAt, r.ReviewerNote,
            r.EvidenceItems.Select(ToEvidence).ToList());

    private static ContributionDetailsDto ToDetails(Contribution c) =>
        new(c.Id, c.IdTask, c.AuthorId, c.PhaseId, StatusText(c.Status), c.CreatedAt, c.ChangedAt,
            ToRevision(c.CurrentRevision),
            c.Revisions.Select(ToRevision).ToList());
}
