using System;
using System.Collections.Generic;
using System.Linq;
using Domain.Results;

namespace Domain.Entities;

public class ContentTargetAudience
{
    private const string NoGroupsMessage =
        "Morate izabrati bar jednu nastavnu grupu ako sadržaj nije namenjen celom izvođenju.";

    public Guid Id { get; set; }
    public Guid ContentId { get; set; }
    public bool IsForWholeCourseExecution { get; set; }
    public List<Guid> TargetGroupIds { get; set; } = new();

    public ContentTargetAudience() { }

    /// <summary>
    /// Pravi publiku sadržaja. Poslovno pravilo: prazan spisak grupa nije zamena za izbor celog
    /// izvođenja, pa se u tom slučaju vraća greška umesto objekta.
    /// </summary>
    public static Result<ContentTargetAudience> Create(
        Guid contentId,
        bool isForWholeCourseExecution,
        List<Guid>? targetGroupIds = null)
    {
        var audience = new ContentTargetAudience
        {
            Id = Guid.NewGuid(),
            ContentId = contentId,
            IsForWholeCourseExecution = isForWholeCourseExecution
        };

        if (!isForWholeCourseExecution)
        {
            if (targetGroupIds == null || !targetGroupIds.Any())
            {
                return Result<ContentTargetAudience>.Failure(GroupErrors.Invalid(NoGroupsMessage));
            }

            audience.TargetGroupIds = targetGroupIds.Distinct().ToList();
        }

        return Result<ContentTargetAudience>.Success(audience);
    }

    /// <summary>Menja publiku po istim pravilima kao <see cref="Create"/>; pri grešci stanje ostaje nepromenjeno.</summary>
    public Result Change(bool isForWholeCourseExecution, IEnumerable<Guid>? targetGroupIds)
    {
        if (isForWholeCourseExecution)
        {
            IsForWholeCourseExecution = true;
            TargetGroupIds = new List<Guid>();
            return Result.Success();
        }

        var groups = (targetGroupIds ?? Enumerable.Empty<Guid>()).Distinct().ToList();

        if (groups.Count == 0)
        {
            return Result.Failure(GroupErrors.Invalid(NoGroupsMessage));
        }

        IsForWholeCourseExecution = false;
        TargetGroupIds = groups;
        return Result.Success();
    }
}
