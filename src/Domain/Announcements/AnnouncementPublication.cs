using Domain.Common;

namespace Domain.Announcements;

/// <summary>
/// US-8.3: jedino mesto gde su definisani prelazi stanja obaveštenja.
/// Dozvoljeno je Nacrt → Objavljeno (upisuje se vreme objave) i Objavljeno → Povučeno (zapis ostaje).
/// Ponovljena objava već objavljenog obaveštenja ništa ne menja. Ostali prelazi se odbijaju kodom, bez izuzetka.
/// </summary>
public sealed class AnnouncementPublication
{
    public Result<Announcement> Publish(Announcement current, DateTimeOffset now)
    {
        if (current.State == AnnouncementState.Published)
        {
            return Result<Announcement>.Success(current);
        }
        if (current.State != AnnouncementState.Draft)
        {
            return Result<Announcement>.Failure(AnnouncementErrorCodes.OnlyDraftCanBePublished, current);
        }

        var published = Announcement.Restore(current.Id, current.OfferingId, current.AuthorId, current.Title, current.Body, AnnouncementState.Published, current.CreatedAt, now, now);
        return Result<Announcement>.Success(published);
    }

    public Result<Announcement> Withdraw(Announcement current, DateTimeOffset now)
    {
        if (current.State != AnnouncementState.Published)
        {
            return Result<Announcement>.Failure(AnnouncementErrorCodes.OnlyPublishedCanBeWithdrawn, current);
        }

        var withdrawn = Announcement.Restore(current.Id, current.OfferingId, current.AuthorId, current.Title, current.Body, AnnouncementState.Withdrawn, current.CreatedAt, current.PublishedAt, now);
        return Result<Announcement>.Success(withdrawn);
    }

    public static string MessageFor(string error) => error switch
    {
        AnnouncementErrorCodes.OnlyDraftCanBePublished => "Objaviti se može samo nacrt. Povučeno obaveštenje se ne može ponovo objaviti.",
        AnnouncementErrorCodes.OnlyPublishedCanBeWithdrawn => "Povući se može samo objavljeno obaveštenje.",
        _ => string.Empty
    };
}
