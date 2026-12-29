using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Application.Announcements;
using Domain.Announcements;
using Domain.Common;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Announcements;


[TestFixture]
public sealed class ListStaffAnnouncementsHandlerTests
{
    private static readonly Guid Teacher = Guid.NewGuid();
    private static readonly Guid Assistant = Guid.NewGuid();
    private static readonly Guid Ers = Guid.NewGuid();
    private static readonly DateTimeOffset Day = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    private static readonly Announcement Draft = Announcement.Restore(Guid.NewGuid(), Ers, Teacher, "Konsultacije", "Konsultacije su u sredu.", AnnouncementState.Draft, Day, default, Day.AddHours(1));
    private static readonly Announcement Published = Announcement.Restore(Guid.NewGuid(), Ers, Assistant, "Vežbe u petak", "Vežbe su u petak u 10h.", AnnouncementState.Published, Day, Day.AddHours(2), Day.AddHours(2));
    private static readonly Announcement Withdrawn = Announcement.Restore(Guid.NewGuid(), Ers, Teacher, "Kolokvijum pomeren", "Kolokvijum je pomeren.", AnnouncementState.Withdrawn, Day, Day.AddHours(3), Day.AddHours(5));

    private Mock<IAnnouncementRepository> _repository = new();
    private Mock<IAnnouncementAccess> _access = new();
    private ListStaffAnnouncementsHandler _handler = new(new Mock<IAnnouncementRepository>().Object, new Mock<IAnnouncementAccess>().Object);

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<IAnnouncementRepository>();
        _repository.Setup(r => r.ListByOfferingAsync(Ers, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Draft, Published, Withdrawn });
        _access = new Mock<IAnnouncementAccess>();
        _access.Setup(a => a.CanWriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        _handler = new ListStaffAnnouncementsHandler(_repository.Object, _access.Object);

    }

    [Test] // Test iz zadatka US-8.8: povučeno obaveštenje ostaje vidljivo osoblju.
    public async Task HandleAsync_WhenAnnouncementIsWithdrawn_StaffStillSeesIt()
    {


        // Act
        var result = await _handler.HandleAsync(Teacher, Ers, string.Empty);

        // Assert
        var list = result.Value!;
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(list, Has.Count.EqualTo(3));
            Assert.That(list.Single(a => a.Id == Withdrawn.Id).StateLabel, Is.EqualTo("Povučeno"));
        });

    }

    [Test]
    public async Task HandleAsync_WhenListed_ShowsStateLabelAuthorAndLastUpdate()
    {
        var result = await _handler.HandleAsync(Teacher, Ers, string.Empty);

        var draft = result.Value!.Single(a => a.Id == Draft.Id);
        var published = result.Value!.Single(a => a.Id == Published.Id);
        Assert.Multiple(() =>
        {
            Assert.That(draft.StateLabel, Is.EqualTo("Nacrt"));
            Assert.That(draft.StateName, Is.EqualTo("Draft"));
            Assert.That(draft.AuthorId, Is.EqualTo(Teacher));
            Assert.That(draft.IsOwn, Is.True);
            Assert.That(draft.UpdatedAt, Is.EqualTo(Day.AddHours(1)));
            Assert.That(published.StateLabel, Is.EqualTo("Objavljeno"));
            Assert.That(published.AuthorId, Is.EqualTo(Assistant));
            Assert.That(published.IsOwn, Is.False);
        });


    }

    [Test]
    public async Task HandleAsync_WhenListed_SortsByLastUpdateNewestFirst()
    {
        var result = await _handler.HandleAsync(Teacher, Ers, string.Empty);

        Assert.That(result.Value!.Select(a => a.Id), Is.EqualTo(new[] { Withdrawn.Id, Published.Id, Draft.Id }));
    }

    [TestCase("nacrt")]
    [TestCase("Draft")]
    [TestCase(" NACRT ")]
    public async Task HandleAsync_WhenFilterIsDraft_ReturnsOnlyDrafts(string filter)
    {
        var result = await _handler.HandleAsync(Teacher, Ers, filter);

        Assert.That(result.Value!.Select(a => a.Id), Is.EqualTo(new[] { Draft.Id }));
    }


    [TestCase("objavljeno")]
    [TestCase("Published")]
    public async Task HandleAsync_WhenFilterIsPublished_ReturnsOnlyPublished(string filter)
    {
        var result = await _handler.HandleAsync(Teacher, Ers, filter);

        Assert.That(result.Value!.Select(a => a.Id), Is.EqualTo(new[] { Published.Id }));
    }

    [TestCase("povuceno")]
    [TestCase("povučeno")]
    [TestCase("Withdrawn")]
    public async Task HandleAsync_WhenFilterIsWithdrawn_ReturnsOnlyWithdrawn(string filter)
    {
        var result = await _handler.HandleAsync(Teacher, Ers, filter);

        Assert.That(result.Value!.Select(a => a.Id), Is.EqualTo(new[] { Withdrawn.Id }));
    }

    [TestCase("arhiva")]
    [TestCase("2")]
    public async Task HandleAsync_WhenFilterIsUnknown_ReturnsStateFilterInvalidWithEmptyList(string filter)
    {
        var result = await _handler.HandleAsync(Teacher, Ers, filter);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(ListStaffAnnouncementsErrorCodes.StateFilterInvalid));
            Assert.That(result.Value, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_WhenUserCannotWrite_ReturnsAccessDeniedAndReadsNothing()
    {
        _access.Setup(a => a.CanWriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(AnnouncementAccessErrorCodes.AccessDenied));

        var result = await _handler.HandleAsync(Teacher, Ers, string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
            Assert.That(result.Value, Is.Empty);
        });
        _repository.Verify(r => r.ListByOfferingAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }



    [Test]
    public async Task HandleAsync_WhenOfferingHasNoAnnouncements_ReturnsEmptyList()
    {
        var otherOffering = Guid.NewGuid();
        _repository.Setup(r => r.ListByOfferingAsync(otherOffering, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Announcement>());

        var result = await _handler.HandleAsync(Teacher, otherOffering, string.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value, Is.Empty);
        });
    }

}

