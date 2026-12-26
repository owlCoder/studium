using Application.Announcements;
using Domain.Announcements;
using Infrastructure.Announcements;
using NUnit.Framework;

namespace Tests.Infrastructure.Announcements;

// US-8.1: tabela obaveštenja u JSON fajlu. Svaki test ima svoj privremeni fajl;
[TestFixture]
public sealed class JsonAnnouncementRepositoryTests
{
    private static readonly Guid Ers = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private string _path = string.Empty;

    [SetUp]
    public void SetUp()
    {
        _path = Path.Combine(Path.GetTempPath(), "obavestenja-" + Guid.NewGuid().ToString("N") + ".json");
    }

    [TearDown]
    public void TearDown()
    {
        File.Delete(_path);
    }

    private JsonAnnouncementRepository Table() => new(_path, Array.Empty<Announcement>());

    private static Announcement Draft(string title = "Vežbe u petak") =>
        Announcement.CreateDraft(Guid.NewGuid(), Ers, Guid.NewGuid(), title, "Tekst.", Now);

    [Test]
    public async Task UpisanoObavestenje_OstajePosleRestarta()
    {
        // Arrange
        var draft = Draft();

        // Act: upis, pa novi objekat nad istim fajlom (restart)
        var added = await Table().AddAsync(draft);
        var found = await Table().FindByIdAsync(draft.Id);

        // Assert
        Assert.Multiple(() =>
        {
            Assert.That(added.IsSuccess, Is.True);
            Assert.That(found.Title, Is.EqualTo("Vežbe u petak"));
            Assert.That(found.State, Is.EqualTo(AnnouncementState.Draft));
        });
    }

    [Test]
    public async Task NepostojeceObavestenje_VracaPrazanObjekat()
    {
        var found = await Table().FindByIdAsync(Guid.NewGuid());

        Assert.That(found.Id, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task IstiId_DrugiPut_SeOdbija()
    {
        var table = Table();
        var draft = Draft();
        await table.AddAsync(draft);

        var again = await table.AddAsync(draft);

        Assert.That(again.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.AlreadyExists));
    }

    [Test]
    public async Task NeispravnoObavestenje_SeNeUpisuje()
    {
        var result = await Table().AddAsync(Draft(title: "   "));

        Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.TitleRequired));
    }

    [Test]
    public async Task Izmena_OstajeUFajlu()
    {
        var draft = Draft();
        await Table().AddAsync(draft);
        var published = Announcement.Restore(draft.Id, draft.OfferingId, draft.AuthorId, draft.Title, draft.Body, AnnouncementState.Published, Now, Now.AddHours(1), Now.AddHours(1));

        await Table().UpdateAsync(published);
        var found = await Table().FindByIdAsync(draft.Id);

        Assert.That(found.State, Is.EqualTo(AnnouncementState.Published));
    }

    [Test]
    public async Task BezFajla_MigracijaPraviFajlSaPocetnimPodacima()
    {
        var table = new JsonAnnouncementRepository(_path, new[] { Draft("Početno obaveštenje") });

        var rows = await table.ListByOfferingAsync(Ers);

        Assert.Multiple(() =>
        {
            Assert.That(File.ReadAllText(_path), Does.Contain("\"version\": 1"));
            Assert.That(rows.Count, Is.EqualTo(1));
        });
    }
}
