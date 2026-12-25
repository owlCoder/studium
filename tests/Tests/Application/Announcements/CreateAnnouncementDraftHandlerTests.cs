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
using Tests.Application.Activities;

namespace Tests.Application.Announcements;

[TestFixture]
public sealed class CreateAnnouncementDraftHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 9, 30, 0, TimeSpan.Zero);
    private static readonly Guid Teacher = Guid.NewGuid();
    private static readonly Guid Ers = Guid.NewGuid();

    private Mock<IAnnouncementRepository> _repository = new();
    private Mock<IAnnouncementAccess> _access = new();
    private List<Announcement> _saved = new();
    private CreateAnnouncementDraftHandler _handler = new(new Mock<IAnnouncementRepository>().Object, new Mock<IAnnouncementAccess>().Object, new FixedTimeProvider(Now));

    [SetUp]
    public void SetUp()
    {
        _saved = new List<Announcement>();
        _repository = new Mock<IAnnouncementRepository>();
        _repository.Setup(r => r.AddAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()))
            .Callback<Announcement, CancellationToken>((announcement, _) => _saved.Add(announcement))
            .ReturnsAsync(Result.Success());
        _access = new Mock<IAnnouncementAccess>();
        _access.Setup(a => a.CanWriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Success());
        _handler = new CreateAnnouncementDraftHandler(_repository.Object, _access.Object, new FixedTimeProvider(Now));
    }


    [Test] 
    public async Task HandleAsync_WhenDraftVezbeUPetak_SavesItInStateDraft()
    {
        // Act
        var result = await _handler.HandleAsync(Teacher, Ers, "Vežbe u petak", "Vežbe su u petak u 10h.");

        // Assert
        var saved = _saved.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value!.State, Is.EqualTo(AnnouncementState.Draft));
            Assert.That(result.Value!.StateName, Is.EqualTo("Draft"));
            Assert.That(saved.State, Is.EqualTo(AnnouncementState.Draft));
            Assert.That(saved.Title, Is.EqualTo("Vežbe u petak"));
            Assert.That(saved.AuthorId, Is.EqualTo(Teacher));
            Assert.That(saved.OfferingId, Is.EqualTo(Ers));
            Assert.That(saved.CreatedAt, Is.EqualTo(Now));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_WhenTitleIsEmptyOrWhitespace_ReturnsTitleRequiredAndSavesNothing(string title)
    {
        var result = await _handler.HandleAsync(Teacher, Ers, title, "Tekst");

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.TitleRequired));
            Assert.That(_saved, Is.Empty);
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_WhenBodyIsEmptyOrWhitespace_ReturnsBodyRequiredAndSavesNothing(string body)
    {
        var result = await _handler.HandleAsync(Teacher, Ers, "Vežbe u petak", body);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Error, Is.EqualTo(AnnouncementErrorCodes.BodyRequired));
            Assert.That(_saved, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_WhenUserCannotWrite_ReturnsAccessDeniedAndSavesNothing()
    {
        _access.Setup(a => a.CanWriteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(AnnouncementAccessErrorCodes.AccessDenied));

        var result = await _handler.HandleAsync(Teacher, Ers, "Vežbe u petak", "Tekst");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementAccessErrorCodes.AccessDenied));
            Assert.That(_saved, Is.Empty);
        });
    }



    [Test]
    public async Task HandleAsync_WhenTextHasSurroundingSpaces_SavesTrimmedText()
    {
        await _handler.HandleAsync(Teacher, Ers, "  Vežbe u petak  ", "  Tekst  ");

        var saved = _saved.Single();
        Assert.Multiple(() =>
        {
            Assert.That(saved.Title, Is.EqualTo("Vežbe u petak"));
            Assert.That(saved.Body, Is.EqualTo("Tekst"));
        });

    }

    [Test]
    public async Task HandleAsync_WhenStorageFails_ReturnsStorageErrorWithEmptyDto()
    {
        _repository.Setup(r => r.AddAsync(It.IsAny<Announcement>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result.Failure(AnnouncementRepositoryErrorCodes.StorageUnavailable));

        var result = await _handler.HandleAsync(Teacher, Ers, "Vežbe u petak", "Tekst");

        Assert.Multiple(() =>
        {
            Assert.That(result.Error, Is.EqualTo(AnnouncementRepositoryErrorCodes.StorageUnavailable));
            Assert.That(result.Value, Is.Not.Null);
            Assert.That(result.Value!.Id, Is.EqualTo(Guid.Empty));
        });
    }


}

