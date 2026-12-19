using Application.Announcements;
using Domain.Announcements;
using Domain.Common;
using Moq;
using NUnit.Framework;
using Tests.Application.Activities;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class EditAnnouncementHandlerTests
{
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 14, 30, 0, TimeSpan.Zero);

    private static readonly Guid Editor = Guid.NewGuid();

    private List<Announcement> _saved = new();

    private EditAnnouncementHandler CreateHandler(Announcement existing) =>
        CreateHandler(existing, Result.Success());

    private EditAnnouncementHandler CreateHandler(Announcement existing, Result access)
    {
        _saved = new List<Announcement>();
        var repository = new Mock<IAnnouncementRepository>();
        repository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        repository.Setup(r => r.UpdateAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()))
            .Callback<Announcement, CancellationToken>((announcement, _) => _saved.Add(announcement))
            .ReturnsAsync(Result.Success());
        var announcementAccess = new Mock<IAnnouncementAccess>();
        announcementAccess.Setup(a => a.CanWriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(access);
        return new EditAnnouncementHandler(repository.Object, announcementAccess.Object, new FixedTimeProvider(Now));
    }

    [Test]
    public async Task IzmenaObjavljenog_MenjaUpdatedAt_ANeCreatedAt()
    {
        var published = Announcement.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Vežbe u petak", "Sala 3", AnnouncementState.Published, Created, Created, Created);
        var handler = CreateHandler(published);

        var result = await handler.HandleAsync(Editor, published.Id, "Vežbe u ponedeljak", "Sala 5");
        var saved = _saved.Single();
        Assert.That(result.IsSuccess, Is.True);
        Assert.That(saved.Title, Is.EqualTo("Vežbe u ponedeljak"));
        Assert.That(saved.Body, Is.EqualTo("Sala 5"));
        Assert.That(saved.UpdatedAt, Is.EqualTo(Now));
        Assert.That(saved.CreatedAt, Is.EqualTo(Created));
        Assert.That(saved.AuthorId, Is.EqualTo(published.AuthorId));
        Assert.That(saved.PublishedAt, Is.EqualTo(Created));
        Assert.That(saved.State, Is.EqualTo(AnnouncementState.Published));
    }

    [Test]
    public async Task PrazanNaslov_VracaTitleRequired_INeUpisuje()
    {
        var draft = Announcement.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Vežbe u petak", "Sala 3", Created);
        var handler = CreateHandler(draft);

        var result = await handler.HandleAsync(Editor, draft.Id, "   ", "Sala 5");
        Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.TitleRequired));

        Assert.That(_saved, Is.Empty);
    }

    [Test]
    public async Task NepostojeceObavestenje_VracaNotFound()
    {
        var handler = CreateHandler(new Announcement());

        var result = await handler.HandleAsync(Editor, Guid.NewGuid(), "Naslov", "Tekst");

        Assert.That(result.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.NotFound));
        Assert.That(_saved, Is.Empty);
    }

    [Test]
    public async Task PovucenoObavestenje_SeNeMenja()
    {
        var withdrawn = Announcement.Restore(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Vežbe u petak", "Sala 3", AnnouncementState.Withdrawn, Created, Created, Created);
        var handler = CreateHandler(withdrawn);

        var result = await handler.HandleAsync(Editor, withdrawn.Id, "Novi naslov", "Novi tekst");
        Assert.That(result.Error, Is.EqualTo(EditAnnouncementErrorCodes.Withdrawn));
        Assert.That(_saved, Is.Empty);
    }

    [Test]
    public async Task OsobljeBezAngazovanja_VracaAccessDenied_INeUpisuje()
    {
        var draft = Announcement.CreateDraft(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Vežbe u petak", "Sala 3", Created);
        var handler = CreateHandler(draft, Result.Failure(AnnouncementAccessErrorCodes.AccessDenied));

        var result = await handler.HandleAsync(Editor, draft.Id, "Vežbe u ponedeljak", "Sala 5");
        Assert.That(result.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
        Assert.That(_saved, Is.Empty);
    }
}
