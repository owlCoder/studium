using Application.Announcements;
using Application.Enrollments;
using Domain.Announcements;
using Domain.Common;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class GetAnnouncementHandlerTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid OtherStudentId = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly DateTimeOffset Created = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static Announcement Create(AnnouncementState state)
    {
        return Announcement.Restore(Guid.NewGuid(), OfferingId, TeacherId, "Vežbe u petak", "Sala 3", state, Created, Created, Created);
    }

    private static GetAnnouncementHandler CreateHandler(params Announcement[] announcements)
    {
        var repository = new Mock<IAnnouncementRepository>();
        repository.Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Announcement());
        foreach (var announcement in announcements)
        {
            repository.Setup(r => r.FindByIdAsync(announcement.Id, It.IsAny<CancellationToken>())).ReturnsAsync(announcement);
        }

        var offerings = new Mock<IStudentOfferingsReader>();
        offerings.Setup(o => o.ListActiveForStudentAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<EnrolledOfferingDto>());
        offerings.Setup(o => o.ListActiveForStudentAsync(StudentId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new EnrolledOfferingDto(OfferingId, "Elementi razvoja softvera", "2026/27") });

        var access = new Mock<IAnnouncementAccess>();
        access.Setup(a => a.CanWriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(AnnouncementAccessErrorCodes.AccessDenied));
        access.Setup(a => a.CanWriteAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());

        return new GetAnnouncementHandler(repository.Object, offerings.Object, access.Object);
    }

    [Test]
    public async Task UpisanStudent_DobijaObjavljenoObavestenje()
    {
        var published = Create(AnnouncementState.Published);
        var handler = CreateHandler(published);

        var result = await handler.HandleAsync(StudentId, published.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Title, Is.EqualTo("Vežbe u petak"));
        Assert.That(result.Value.State, Is.EqualTo("Objavljeno"));
    }

    [Test]
    public async Task PromenaIdUUrlNaNacrt_StudentDobijaNotFound()
    {
        var published = Create(AnnouncementState.Published);
        var draft = Create(AnnouncementState.Draft);
        var handler = CreateHandler(published, draft);

        var result = await handler.HandleAsync(StudentId, draft.Id);

        Assert.That(result.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.NotFound));
        Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
        Assert.That(result.Value.Title, Is.Empty);
    }

    [Test]
    public async Task NepostojeceINedostupno_IstaGreska()
    {
        var published = Create(AnnouncementState.Published);
        var handler = CreateHandler(published);

        var missing = await handler.HandleAsync(OtherStudentId, Guid.NewGuid());
        var foreign = await handler.HandleAsync(OtherStudentId, published.Id);

        Assert.That(foreign.Error, Is.EqualTo(missing.Error));
        Assert.That(foreign.Value.Id, Is.EqualTo(missing.Value.Id));
    }

    [Test]
    public async Task AngazovanoOsoblje_VidiNacrt()
    {
        var draft = Create(AnnouncementState.Draft);
        var handler = CreateHandler(draft);

        var result = await handler.HandleAsync(TeacherId, draft.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.State, Is.EqualTo("Nacrt"));
    }

    [Test]
    public async Task PovucenoObavestenje_NikoNeVidi()
    {
        var withdrawn = Create(AnnouncementState.Withdrawn);
        var handler = CreateHandler(withdrawn);

        var forTeacher = await handler.HandleAsync(TeacherId, withdrawn.Id);
        var forStudent = await handler.HandleAsync(StudentId, withdrawn.Id);

        Assert.That(forTeacher.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.NotFound));
        Assert.That(forStudent.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.NotFound));
    }
}
