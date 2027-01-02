using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Domain.Results;
using GroupErrors = Domain.Entities.GroupErrors;

namespace Application.ContentAudience;

public class SetContentTargetAudienceHandler
{
    private readonly IContentTargetAudienceRepository _repository;
    private readonly IContentLookupForAudience _contentLookup;
    private readonly IGroupLookupForAudience _groupLookup;

    public SetContentTargetAudienceHandler(
        IContentTargetAudienceRepository repository,
        IContentLookupForAudience contentLookup,
        IGroupLookupForAudience groupLookup)
    {
        _repository = repository;
        _contentLookup = contentLookup;
        _groupLookup = groupLookup;
    }

    public async Task<Result> Handle(SetContentTargetAudienceCommand request, CancellationToken cancellationToken)
    {
        if (request == null) return Result.Failure(GroupErrors.Invalid("Zahtev ne moze biti prazan!"));

        if (request.ContentId == Guid.Empty)
        {
            return Result.Failure(GroupErrors.Invalid("ID sadržaja ne može biti prazan!"));
        }

        // 1. Provera postojanja sadržaja
        var contentExists = await _contentLookup.ExistsAsync(request.ContentId, cancellationToken);
        if (!contentExists)
        {
            return Result.Failure(GroupErrors.NotFound("Navedeni nastavni sadržaj ne postoji."));
        }

        // 2. PROVERA AUTORIZACIJE: Da li ulogovani nastavnik sme da uređuje ovaj sadržaj?
        var canEdit = await _contentLookup.CanInstructorEditContentAsync(request.ContentId, request.InstructorId, cancellationToken);
        if (!canEdit)
        {
            return Result.Failure(GroupErrors.Forbidden("Nastavnik nema ovlašćenje da uređuje ovaj sadržaj ili izvođenje kursa."));
        }

        // 3. Poslovno pravilo: Ako nije za celo izvođenje, proveri grupe
        if (!request.IsForWholeCourseExecution)
        {
            if (request.TargetGroupIds == null || !request.TargetGroupIds.Any())
            {
                return Result.Failure(GroupErrors.Invalid("Prazan spisak grupa nije zamena za izbor celog izvođenja."));
            }

            var courseExecutionId = await _contentLookup.GetCourseExecutionIdAsync(request.ContentId, cancellationToken);
            var groupsValid = await _groupLookup.AllGroupsBelongToCourseExecutionAsync(request.TargetGroupIds, courseExecutionId, cancellationToken);

            if (!groupsValid)
            {
                return Result.Failure(GroupErrors.Conflict("Izabrane grupe ne pripadaju istom izvođenju predmeta kao sadržaj."));
            }
        }

        var existingAudience = await _repository.GetByContentIdAsync(request.ContentId, cancellationToken);

        if (existingAudience != null)
        {
            // Priča AO: izmena postojeće publike ide kroz domensku metodu (ista pravila kao pri kreiranju).
            var changed = existingAudience.Change(request.IsForWholeCourseExecution, request.TargetGroupIds);
            if (!changed.IsSuccess)
            {
                return changed;
            }

            await _repository.AddOrUpdateAsync(existingAudience, cancellationToken);
        }
        else
        {
            var created = Domain.Entities.ContentTargetAudience.Create(
                request.ContentId,
                request.IsForWholeCourseExecution,
                request.TargetGroupIds);

            if (!created.IsSuccess)
            {
                return Result.Failure(created.Error);
            }

            await _repository.AddOrUpdateAsync(created.Value, cancellationToken);
        }

        await _repository.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
