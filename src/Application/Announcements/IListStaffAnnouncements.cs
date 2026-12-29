using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;

namespace Application.Announcements;


public interface IListStaffAnnouncements
{
    
    Task<Result<IReadOnlyList<StaffAnnouncementDto>>> HandleAsync(Guid userId, Guid offeringId, string stateFilter, CancellationToken cancellationToken = default);
}
