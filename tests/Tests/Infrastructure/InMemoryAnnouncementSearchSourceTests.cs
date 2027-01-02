using Application.Access;
using Application.Search;
using Domain.Search;
using Infrastructure.Search;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-14: obaveštenje na predmetu se pronalazi po naslovu i tekstu.
/// </summary>
[TestFixture]
public sealed class InMemoryAnnouncementSearchSourceTests
{
    private static readonly Guid Ers = Guid.NewGuid();
    private static readonly Guid Oib = Guid.NewGuid();
    private static readonly Guid PublishedId = Guid.NewGuid();
    private static readonly Guid DraftId = Guid.NewGuid();
    private static readonly Guid OibNoticeId = Guid.NewGuid();

    private static InMemoryAnnouncementSearchSource Create() => new(new[]
    {
        new SearchableItem(PublishedId, ContentType.Announcement, Ers,
            "Raspored kolokvijuma", "Kolokvijum je u petak u 10h.", ContentState.Published),
        new SearchableItem(DraftId, ContentType.Announcement, Ers,
            "Rezultati ispita", "Nacrt, još nije provereno.", ContentState.Draft),
        new SearchableItem(OibNoticeId, ContentType.Announcement, Oib,
            "Nadoknada predavanja", "Predavanje se nadoknađuje u sredu.", ContentState.Published),
        new SearchableItem(Guid.NewGuid(), ContentType.Material, Ers,
            "Kolokvijum - primeri", "Materijal, ne obaveštenje.", ContentState.Published)
    });

    [Test]
    public async Task SearchAsync_FindsAnnouncementByTitle_IgnoringCase()
    {
        var result = await Create().SearchAsync("RASPORED", null);

        Assert.Multiple(() =>
        {
            Assert.That(result.Single().Id, Is.EqualTo(PublishedId));
            Assert.That(result.Single().Type, Is.EqualTo(ContentType.Announcement));
        });
    }

    [Test]
    public async Task SearchAsync_FindsAnnouncementByText()
    {
        var result = await Create().SearchAsync("sredu", null);

        Assert.That(result.Single().Id, Is.EqualTo(OibNoticeId));
    }

    [Test]
    public async Task SearchAsync_ReturnsOnlyAnnouncements_NotMaterials()
    {
        var result = await Create().SearchAsync("kolokvijum", null);

        Assert.That(result.Select(r => r.Id), Is.EqualTo(new[] { PublishedId }));
    }

    [Test]
    public async Task SearchAsync_DraftKeepsItsState()
    {
        var result = await Create().SearchAsync("rezultati", null);

        Assert.That(result.Single().State, Is.EqualTo(ContentState.Draft));
    }

    [Test]
    public async Task SearchAsync_WithOffering_ReturnsOnlyThatOffering()
    {
        var result = await Create().SearchAsync("predavanj", Ers);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task SearchAsync_EmptyText_ReturnsEmpty()
    {
        var result = await Create().SearchAsync("   ", null);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task SearchAsync_NullData_ReturnsEmpty()
    {
        var source = new InMemoryAnnouncementSearchSource(null);

        var result = await source.SearchAsync("kolokvijum", null);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task SearchAsync_SkipsIncompleteItems()
    {
        var source = new InMemoryAnnouncementSearchSource(new SearchableItem?[]
        {
            null,
            new SearchableItem(Guid.Empty, ContentType.Announcement, Ers, "Bez id-a", null, ContentState.Published),
            new SearchableItem(Guid.NewGuid(), ContentType.Announcement, Ers, "   ", "Bez naslova", ContentState.Published)
        });

        var result = await source.SearchAsync("bez", null);

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task Result_LinksToAnnouncementPage()
    {
        var item = (await Create().SearchAsync("raspored", null)).Single();
        var dto = SearchResultDto.FromItem(item, "raspored");

        Assert.That(dto.Link, Is.EqualTo($"/announcements/{PublishedId}"));
    }
}
