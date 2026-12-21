using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Common;

namespace Application.Announcements;


public interface ICreateAnnouncementDraft
{
    Task<Result<AnnouncementDraftDto>> HandleAsync(Guid userId, Guid offeringId, string title, string body, CancellationToken cancellationToken = default);
}
