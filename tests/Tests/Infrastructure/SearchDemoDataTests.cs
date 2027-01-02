using Application.Access;
using Domain.Search;
using Infrastructure.Demo;
using Infrastructure.Search;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// US-14: demo podaci sadrže objavljeno obaveštenje i nacrt na predmetu.
/// </summary>
[TestFixture]
public sealed class SearchDemoDataTests
{
    [Test]
    public void Announcements_ContainPublishedAndDraft()
    {
        var items = SearchDemoData.CreateAnnouncements();

        Assert.Multiple(() =>
        {
            Assert.That(items.Any(i => i.State == ContentState.Published), Is.True);
            Assert.That(items.Any(i => i.State == ContentState.Draft), Is.True);
            Assert.That(items.All(i => i.Type == ContentType.Announcement && i.IsComplete), Is.True);
        });
    }

    [Test]
    public void Announcements_BelongToDemoOfferings()
    {
        var offerings = SearchDemoData.CreateAnnouncements().Select(i => i.OfferingId).Distinct();

        Assert.That(offerings, Is.SubsetOf(new[] { DemoData.ErsId, DemoData.OibId }));
    }

    [Test]
    public async Task DemoSource_Kolokvijum_FindsNoticeAndDraftOnErs()
    {
        var source = SearchDemoData.CreateAnnouncementSource();

        var result = await source.SearchAsync("kolokvijum", DemoData.ErsId);

        Assert.That(result.Select(i => i.Id), Is.EquivalentTo(new[]
        {
            SearchDemoData.ErsKolokvijumNoticeId,
            SearchDemoData.ErsKolokvijumDraftId
        }));
    }
}
