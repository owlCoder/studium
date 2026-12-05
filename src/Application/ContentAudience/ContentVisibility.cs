using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Application.Groups;

namespace Application.ContentAudience;


public interface IContentVisibility
{
    Task<bool> IsVisibleToStudentAsync(Guid contentId, Guid studentId, CancellationToken cancellationToken);

    /// <summary>Vraća podskup prosleđenih sadržaja koje student sme da vidi (redosled se čuva).</summary>
    Task<IReadOnlyList<Guid>> FilterVisibleAsync(
        IEnumerable<Guid> contentIds,
        Guid studentId,
        CancellationToken cancellationToken);
}

public sealed class ContentVisibilityService : IContentVisibility
{
    private readonly IContentTargetAudienceRepository _audiences;
    private readonly IGroupMembershipRepository _memberships;

    public ContentVisibilityService(
        IContentTargetAudienceRepository audiences,
        IGroupMembershipRepository memberships)
    {
        _audiences = audiences ?? throw new ArgumentNullException(nameof(audiences));
        _memberships = memberships ?? throw new ArgumentNullException(nameof(memberships));
    }

    /// <summary>Čisto pravilo vidljivosti, bez pristupa podacima (lako se testira).</summary>
    public static bool IsVisible(
        Domain.Entities.ContentTargetAudience? audience,
        IReadOnlyCollection<Guid> studentActiveGroupIds)
    {
        if (audience == null || audience.IsForWholeCourseExecution)
        {
            return true;
        }

        return audience.TargetGroupIds.Any(groupId => studentActiveGroupIds.Contains(groupId));
    }

    public async Task<bool> IsVisibleToStudentAsync(
        Guid contentId,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        var audience = await _audiences.GetByContentIdAsync(contentId, cancellationToken);
        var activeGroupIds = await GetActiveGroupIdsAsync(studentId, cancellationToken);

        return IsVisible(audience, activeGroupIds);
    }

    public async Task<IReadOnlyList<Guid>> FilterVisibleAsync(
        IEnumerable<Guid> contentIds,
        Guid studentId,
        CancellationToken cancellationToken)
    {
        var activeGroupIds = await GetActiveGroupIdsAsync(studentId, cancellationToken);
        var visible = new List<Guid>();

        foreach (var contentId in contentIds)
        {
            var audience = await _audiences.GetByContentIdAsync(contentId, cancellationToken);

            if (IsVisible(audience, activeGroupIds))
            {
                visible.Add(contentId);
            }
        }

        return visible;
    }

    private async Task<IReadOnlyCollection<Guid>> GetActiveGroupIdsAsync(
        Guid studentId,
        CancellationToken cancellationToken)
    {
        var active = await _memberships.GetActiveByStudentIdAsync(studentId, cancellationToken);
        return active.Select(m => m.GroupId).ToHashSet();
    }
}