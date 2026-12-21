namespace Api.Announcements;

public sealed class CreateAnnouncementDraftRequest
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}

