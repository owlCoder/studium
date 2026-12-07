using Application.Access;
using Application.Search;
using Domain.Search;
using Infrastructure.Demo;

namespace Infrastructure.Search;

/// <summary>
/// Demo podaci za pretragu obaveštenja na predmetu (ST-018, KT2 US-14).
/// Koriste ista izvođenja kao <see cref="DemoData"/> (ERS i OIB).
/// Sadrže objavljeno obaveštenje i nacrt, da se vidi da student ne dobija nacrt (US-15).
/// </summary>
public static class SearchDemoData
{
    public static readonly Guid ErsKolokvijumNoticeId = Guid.Parse("a0000000-0000-0000-0000-000000000001");
    public static readonly Guid ErsKolokvijumDraftId = Guid.Parse("a0000000-0000-0000-0000-000000000002");
    public static readonly Guid OibNoticeId = Guid.Parse("a0000000-0000-0000-0000-000000000003");

    public static IReadOnlyList<SearchableItem> CreateAnnouncements()
    {
        return new[]
        {
            new SearchableItem(
                ErsKolokvijumNoticeId,
                ContentType.Announcement,
                DemoData.ErsId,
                "Raspored kolokvijuma",
                "Prvi kolokvijum je u petak u 10h, sala 101.",
                ContentState.Published),
            new SearchableItem(
                ErsKolokvijumDraftId,
                ContentType.Announcement,
                DemoData.ErsId,
                "Rezultati kolokvijuma",
                "Nacrt: rezultati još nisu provereni.",
                ContentState.Draft),
            new SearchableItem(
                OibNoticeId,
                ContentType.Announcement,
                DemoData.OibId,
                "Nadoknada predavanja",
                "Predavanje iz kriptografije se nadoknađuje u sredu.",
                ContentState.Published)
        };
    }

    public static ISearchableContentSource CreateAnnouncementSource()
    {
        return new InMemoryAnnouncementSearchSource(CreateAnnouncements());
    }
}
