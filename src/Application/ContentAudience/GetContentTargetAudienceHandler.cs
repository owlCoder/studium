using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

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
        _repository = repository;
        _contentLookup = contentLookup;
    }

    public async Task<Result<ContentTargetAudienceView>> Handle(
        Guid contentId,
        Guid instructorId,
        CancellationToken cancellationToken)
    {
        if (contentId == Guid.Empty)
        {
            return Result<ContentTargetAudienceView>.Failure(
                GroupErrors.Invalid("ID sadržaja ne može biti prazan!"));
        }

        if (!await _contentLookup.ExistsAsync(contentId, cancellationToken))
        {
            return Result<ContentTargetAudienceView>.Failure(
                GroupErrors.NotFound("Navedeni nastavni sadržaj ne postoji."));
        }

        if (!await _contentLookup.CanInstructorEditContentAsync(contentId, instructorId, cancellationToken))
        {
            return Result<ContentTargetAudienceView>.Failure(
                GroupErrors.Forbidden("Nastavnik nema ovlašćenje da uređuje ovaj sadržaj ili izvođenje kursa."));
        }

        var audience = await _repository.GetByContentIdAsync(contentId, cancellationToken);

        if (audience == null)
        {
            return Result<ContentTargetAudienceView>.Success(
                new ContentTargetAudienceView(contentId, true, new List<Guid>(), false));
        }

        return Result<ContentTargetAudienceView>.Success(
            new ContentTargetAudienceView(
                contentId,
                audience.IsForWholeCourseExecution,
                audience.TargetGroupIds.ToList(),
                true));
    }
}
