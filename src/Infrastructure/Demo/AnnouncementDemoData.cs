using Domain.Announcements;

namespace Infrastructure.Demo;

/// <summary>
/// Početni testni podaci tabele obaveštenja (US-8.1): ERS 2026/27, autor je demo nastavnik
/// angažovan na tom izvođenju (US-7.2). Po jedno obaveštenje u svakom stanju, plus još jedno objavljeno,
/// da student ima dva objavljena, a ne vidi nacrt ni povučeno (US-8.6).
/// </summary>
public static class AnnouncementDemoData
{
    public static readonly Guid ErsOfferingId = Guid.Parse("33333333-0000-0000-0000-000000000001");

    public static IReadOnlyList<Announcement> Create()
    {
        var author = DemoData.DemoTeacherId;
        var day = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

        return new[]
        {
            Announcement.Restore(Guid.Parse("88888888-0000-0000-0000-000000000001"), ErsOfferingId, author, "Vežbe u petak", "Vežbe su u petak u 10h, u učionici A1.", AnnouncementState.Published, day, day.AddHours(1), day.AddHours(1)),
            Announcement.Restore(Guid.Parse("88888888-0000-0000-0000-000000000002"), ErsOfferingId, author, "Prvi kolokvijum", "Prvi kolokvijum je 15. decembra u 12h.", AnnouncementState.Published, day.AddDays(1), day.AddDays(1).AddHours(2), day.AddDays(1).AddHours(2)),
            Announcement.CreateDraft(Guid.Parse("88888888-0000-0000-0000-000000000003"), ErsOfferingId, author, "Konsultacije", "Termin konsultacija biće objavljen naknadno.", day.AddDays(2)),
            Announcement.Restore(Guid.Parse("88888888-0000-0000-0000-000000000004"), ErsOfferingId, author, "Otkazano predavanje", "Predavanje u utorak se ne održava.", AnnouncementState.Withdrawn, day.AddDays(3), day.AddDays(3).AddHours(1), day.AddDays(4))
        };
    }
}
