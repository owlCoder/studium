using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Domain.Announcements;

namespace Application.Announcements;


public sealed class AnnouncementDraftDto
{
    public AnnouncementDraftDto() { }

    public AnnouncementDraftDto(Announcement announcement)
    {
        Id = announcement.Id;
        OfferingId = announcement.OfferingId;
        AuthorId = announcement.AuthorId;
        Title = announcement.Title;
        Body = announcement.Body;
        State = announcement.State;
        CreatedAt = announcement.CreatedAt;

    }

    public Guid Id { get; init; }
    public Guid OfferingId { get; init; }
    public Guid AuthorId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public AnnouncementState State { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    public string StateName => State.ToString();

}



