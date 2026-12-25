using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Announcements;
using Domain.Common;

namespace Application.Announcements;


public sealed class CreateAnnouncementDraftHandler : ICreateAnnouncementDraft
{

    private readonly IAnnouncementRepository _announcements;
    private readonly IAnnouncementAccess _access;
    private readonly TimeProvider _time;

    public CreateAnnouncementDraftHandler(IAnnouncementRepository announcements, IAnnouncementAccess access, TimeProvider time)
    {
        _announcements = announcements;
        _access = access;
        _time = time;

    }

    public async Task<Result<AnnouncementDraftDto>> HandleAsync(Guid userId, Guid offeringId, string title, string body, CancellationToken cancellationToken = default)
    {
        var access = await _access.CanWriteAsync(userId, offeringId, cancellationToken);
        if (!access.IsSuccess)
        {
            return Result<AnnouncementDraftDto>.Failure(access.Error, new AnnouncementDraftDto());
        }

        var draft = Announcement.CreateDraft(Guid.NewGuid(), offeringId, userId, Clean(title), Clean(body), _time.GetUtcNow());

        
        var valid = draft.Validate();

        if (!valid.IsSuccess)
        {
            return Result<AnnouncementDraftDto>.Failure(valid.Error, new AnnouncementDraftDto());
        }

        var saved = await _announcements.AddAsync(draft, cancellationToken);
        if (!saved.IsSuccess)
        {
            return Result<AnnouncementDraftDto>.Failure(saved.Error, new AnnouncementDraftDto());
        }

        return Result<AnnouncementDraftDto>.Success(new AnnouncementDraftDto(draft));
    }

    private static string Clean(string text) => text is string value ? value.Trim() : string.Empty;

}

