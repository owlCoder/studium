using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Application.ContentAudience;

/// <summary>
/// Priča AO: prikaz trenutne ciljne publike sadržaja, da nastavnik vidi šta menja.
/// <c>IsExplicit = false</c> znači da publika nikada nije podešena; tada važi podrazumevano
/// "celo izvođenje" (isto ponašanje kao kod pregleda sadržaja studenta; otvoreno pitanje u ADR-u).
/// </summary>
public record ContentTargetAudienceView(
    Guid ContentId,
    bool IsForWholeCourseExecution,
    IReadOnlyList<Guid> TargetGroupIds,
    bool IsExplicit);

public class GetContentTargetAudienceHandler
{
    private readonly IContentTargetAudienceRepository _repository;
    private readonly IContentLookupForAudience _contentLookup;

    public GetContentTargetAudienceHandler(
        IContentTargetAudienceRepository repository,
        IContentLookupForAudience contentLookup)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _contentLookup = contentLookup ?? throw new ArgumentNullException(nameof(contentLookup));
    }

    public async Task<ContentTargetAudienceView> Handle(
        Guid contentId,
        Guid instructorId,
        CancellationToken cancellationToken)
    {
        if (contentId == Guid.Empty)
        {
            throw new ArgumentException("ID sadržaja ne može biti prazan!", nameof(contentId));
        }

        if (!await _contentLookup.ExistsAsync(contentId, cancellationToken))
        {
            throw new KeyNotFoundException("Navedeni nastavni sadržaj ne postoji.");
        }

        if (!await _contentLookup.CanInstructorEditContentAsync(contentId, instructorId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Nastavnik nema ovlašćenje da uređuje ovaj sadržaj ili izvođenje kursa.");
        }

        var audience = await _repository.GetByContentIdAsync(contentId, cancellationToken);

        if (audience == null)
        {
            return new ContentTargetAudienceView(contentId, true, new List<Guid>(), false);
        }

        return new ContentTargetAudienceView(
            contentId,
            audience.IsForWholeCourseExecution,
            audience.TargetGroupIds.ToList(),
            true);
    }
}

