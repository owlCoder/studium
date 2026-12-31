namespace Application.Announcements;

/// <summary>
/// US-8.9: ime autora obaveštenja za prikaz studentu.
/// Kada autor nije poznat, vraća se <see cref="AnnouncementAuthor.Unknown"/>, nikad prazno ime.
/// </summary>
public interface IAnnouncementAuthorNames
{
    Task<string> NameOfAsync(Guid authorId, CancellationToken cancellationToken = default);
}

public static class AnnouncementAuthor
{
    public const string Unknown = "Nastavno osoblje";
}
