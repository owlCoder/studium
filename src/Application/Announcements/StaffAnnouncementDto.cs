using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Announcements;

namespace Application.Announcements;

public sealed class StaffAnnouncementDto
{
    public StaffAnnouncementDto() { }

    public StaffAnnouncementDto(Announcement announcement, Guid viewerId)
    {
        Id = announcement.Id;
        OfferingId = announcement.OfferingId;
        Title = announcement.Title;
        Body = announcement.Body;
        State = announcement.State;
        StateLabel = AnnouncementStateLabels.For(announcement.State);
        AuthorId = announcement.AuthorId;
        IsOwn = announcement.AuthorId == viewerId;
        UpdatedAt = announcement.UpdatedAt;

    }

    public Guid Id { get; init; }
    public Guid OfferingId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public AnnouncementState State { get; init; }
    public string StateLabel { get; init; } = string.Empty;
    public Guid AuthorId { get; init; }
    public bool IsOwn { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }

    public string StateName => State.ToString();
}

