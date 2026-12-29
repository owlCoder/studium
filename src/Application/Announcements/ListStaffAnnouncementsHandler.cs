using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;
public sealed class ListStaffAnnouncementsHandler : IListStaffAnnouncements
{
    private readonly IAnnouncementRepository _announcements;
    private readonly IAnnouncementAccess _access;

    public ListStaffAnnouncementsHandler(IAnnouncementRepository announcements, IAnnouncementAccess access)
    {
        _announcements = announcements;
        _access = access;
    }

    public async Task<Result<IReadOnlyList<StaffAnnouncementDto>>> HandleAsync(Guid userId, Guid offeringId, string stateFilter, CancellationToken cancellationToken = default)
    {
        
        var access = await _access.CanWriteAsync(userId, offeringId, cancellationToken);
        if (!access.IsSuccess)
        {
            return Result<IReadOnlyList<StaffAnnouncementDto>>.Failure(access.Error, Array.Empty<StaffAnnouncementDto>());
        }

        var showAll = string.IsNullOrWhiteSpace(stateFilter);
        var wanted = AnnouncementState.Draft;
        if (!showAll && !AnnouncementStateLabels.TryParse(stateFilter, out wanted))
        {
            return Result<IReadOnlyList<StaffAnnouncementDto>>.Failure(ListStaffAnnouncementsErrorCodes.StateFilterInvalid, Array.Empty<StaffAnnouncementDto>());
        }

        var rows = await _announcements.ListByOfferingAsync(offeringId, cancellationToken);
        var list = rows
            .Where(announcement => showAll || announcement.State == wanted)
            .OrderByDescending(announcement => announcement.UpdatedAt)
            .Select(announcement => new StaffAnnouncementDto(announcement, userId))
            .ToArray();

        return Result<IReadOnlyList<StaffAnnouncementDto>>.Success(list);
    }
}
