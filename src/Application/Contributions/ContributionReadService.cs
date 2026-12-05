using Domain.Common;
using Domain.Enums;
using Domain.Models;

namespace Application.Contributions;

/// <summary>
/// ST-026 (Read): pregled doprinosa. Zavisi samo od apstrakcija (<see cref="IContributionReader"/>,
/// <see cref="IContributionOfferingReader"/>), pa se testira bez infrastrukture.
/// Pravo pristupa se odlučuje na JEDNOM mestu, <see cref="CanView"/>.
/// </summary>
public sealed class ContributionReadService : IContributionReadService
{
    private readonly IContributionReader _reader;
    private readonly IContributionOfferingReader _offerings;

    public ContributionReadService(IContributionReader reader, IContributionOfferingReader offerings)
    {
        _reader = reader;
        _offerings = offerings;
    }

    public Result<IReadOnlyList<ContributionSummaryDto>> List(ContributionViewer viewer)
    {
        if (viewer is null || viewer.UserId == Guid.Empty)
        {
            return Result<IReadOnlyList<ContributionSummaryDto>>.Failure(
                ContributionErrorCodes.UserRequired, Array.Empty<ContributionSummaryDto>());
        }

        // Osoblje bira iz svih doprinosa, a zatim se filtrira po izvođenju; svi ostali čitaju samo svoje.
        IReadOnlyList<Contribution> candidates = viewer.IsTeachingStaff
            ? _reader.GetAll()
            : _reader.GetByAuthor(viewer.UserId);

        var visible = candidates
            .Where(contribution => CanView(viewer, contribution))
            .OrderByDescending(contribution => contribution.ChangedAt)
            .Select(ToSummary)
            .ToList();

        return Result<IReadOnlyList<ContributionSummaryDto>>.Success(visible);
    }

    public Result<ContributionDetailsDto> GetDetails(ContributionViewer viewer, Guid contributionId)
    {
        if (viewer is null || viewer.UserId == Guid.Empty)
            return Result<ContributionDetailsDto>.Failure(ContributionErrorCodes.UserRequired, new ContributionDetailsDto());

        var contribution = _reader.GetById(contributionId);

        // Isti kod za „ne postoji" i „nemate pravo", da se ne otkriva postojanje tuđeg zapisa.
        if (contribution is null || !CanView(viewer, contribution))
            return Result<ContributionDetailsDto>.Failure(ContributionErrorCodes.NotAvailable, new ContributionDetailsDto());

        return Result<ContributionDetailsDto>.Success(ToDetails(contribution));
    }

    // Jedino mesto gde se odlučuje ko sme da vidi doprinos:
    // autor ili nastavno osoblje angažovano na izvođenju kome pripada zaduženje doprinosa.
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

    private static ContributionSummaryDto ToSummary(Contribution contribution) =>
        new(contribution.Id, contribution.IdTask, contribution.AuthorId, contribution.PhaseId,
            StatusText(contribution.Status), contribution.CreatedAt, contribution.ChangedAt);

    private static EvidenceDto ToEvidence(Evidence evidence) =>
        new(evidence.Id, evidence.IsLink ? "Veza" : "Datoteka",
            evidence.IsLink ? evidence.Link : evidence.FilePath, evidence.AddedAt);

    private static ContributionRevisionDto ToRevision(ContributionRevision revision) =>
        new(revision.RevisionNumber, revision.Description, revision.CreatedAt, revision.ReviewerNote,
            revision.EvidenceItems.Select(ToEvidence).ToList());

    private static ContributionDetailsDto ToDetails(Contribution contribution) =>
        new(contribution.Id, contribution.IdTask, contribution.AuthorId, contribution.PhaseId,
            StatusText(contribution.Status), contribution.CreatedAt, contribution.ChangedAt,
            ToRevision(contribution.CurrentRevision),
            contribution.Revisions.Select(ToRevision).ToList());
}
