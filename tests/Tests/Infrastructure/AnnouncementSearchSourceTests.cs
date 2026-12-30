using Application.Access;
using Application.Announcements;
using Application.Search;
using Domain.Announcements;
using Infrastructure.Search;
using Moq;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class AnnouncementSearchSourceTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static Announcement Create(string title, AnnouncementState state)
    {
        return Announcement.Restore(Guid.NewGuid(), OfferingId, Guid.NewGuid(), title, "Sala 3", state, Created, Created, Created);
    }

    private static Mock<IAnnouncementRepository> Repository(params Announcement[] announcements)
    {
        var repository = new Mock<IAnnouncementRepository>();
        repository.Setup(r => r.ListAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync(announcements);
        return repository;
    }

    [Test]
    public async Task StudentUPretraziNeVidiNacrt_IBrojPogodakaGaNeBroji()
    {
        var published = Create("Vežbe u petak", AnnouncementState.Published);
        var draft = Create("Vežbe u subotu", AnnouncementState.Draft);
        var memberships = new Mock<IMembershipReader>();
        memberships.Setup(m => m.IsActiveStudentAsync(StudentId, OfferingId, It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var search = new SearchContentHandler(
            new ISearchableContentSource[] { new AnnouncementSearchSource(Repository(published, draft).Object) },
            new ContentAccessPolicy(memberships.Object));

        var result = await search.HandleAsync(new SearchContentRequest(new UserContext(StudentId, UserRole.Student), "Vežbe"));

        Assert.That(result.TotalCount, Is.EqualTo(1));
        Assert.That(result.Items.Single().Id, Is.EqualTo(published.Id));
    }

    [Test]
    public async Task Izvor_TraziUNaslovuITekstuISamoNaZadatomIzvodjenju()
    {
        var match = Create("Kolokvijum", AnnouncementState.Published);
        var other = Announcement.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Kolokvijum", "Sala 3", AnnouncementState.Published, Created, Created, Created);
        var source = new AnnouncementSearchSource(Repository(match, other).Object);

        var byTitle = await source.SearchAsync("kolokvijum", OfferingId);
        var byBody = await source.SearchAsync("sala", OfferingId);

        Assert.That(byTitle.Select(item => item.Id), Is.EqualTo(new[] { match.Id }));
        Assert.That(byBody.Select(item => item.Id), Is.EqualTo(new[] { match.Id }));
    }
}
