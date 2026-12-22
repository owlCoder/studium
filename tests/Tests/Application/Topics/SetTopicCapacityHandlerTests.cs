using Application.Topics;
using Domain.Topics;
using Moq;
using NUnit.Framework;

namespace Tests.Application.Topics;

[TestFixture]
public sealed class SetTopicCapacityHandlerTests
{
    private static readonly Guid TopicId = Guid.NewGuid();

    private Mock<ITopicCapacityRepository> _repository = null!;
    private Mock<ITopicCapacityAccess> _access = null!;
    private SetTopicCapacityHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new Mock<ITopicCapacityRepository>();
        _access = new Mock<ITopicCapacityAccess>();
        _access.Setup(x => x.CheckAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TopicCapacityAccess.Allowed);
        _handler = new SetTopicCapacityHandler(_repository.Object, _access.Object);
    }

    [Test]
    public async Task HandleAsync_SavesCapacityForAuthorizedTeacher()
    {
        var result = await _handler.HandleAsync(new SetTopicCapacityCommand(TopicId, 2));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(SetTopicCapacityStatus.Saved));
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Capacity!.Value, Is.EqualTo(2));
        });
        _repository.Verify(x => x.SaveAsync(
            TopicId,
            It.Is<TopicCapacity>(c => c.Value == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestCase(0)]
    [TestCase(-3)]
    public async Task HandleAsync_RejectsInvalidCapacityWithoutSaving(int capacity)
    {
        var result = await _handler.HandleAsync(new SetTopicCapacityCommand(TopicId, capacity));

        Assert.Multiple(() =>
        {
            Assert.That(result.Status, Is.EqualTo(SetTopicCapacityStatus.InvalidRequest));
            Assert.That(result.Error, Is.Not.Empty);
            Assert.That(result.Capacity, Is.Null);
        });
        VerifyNothingSaved();
    }

    [Test]
    public async Task HandleAsync_RejectsTeacherWithoutAccessWithoutSaving()
    {
        _access.Setup(x => x.CheckAsync(TopicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TopicCapacityAccess.Denied);

        var result = await _handler.HandleAsync(new SetTopicCapacityCommand(TopicId, 2));

        Assert.That(result.Status, Is.EqualTo(SetTopicCapacityStatus.Forbidden));
        VerifyNothingSaved();
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeValidatingInput()
    {
        _access.Setup(x => x.CheckAsync(TopicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TopicCapacityAccess.Denied);

        var result = await _handler.HandleAsync(new SetTopicCapacityCommand(TopicId, 0));

        Assert.That(result.Status, Is.EqualTo(SetTopicCapacityStatus.Forbidden));
    }

    [Test]
    public async Task HandleAsync_ReportsMissingTopicWithoutSaving()
    {
        _access.Setup(x => x.CheckAsync(TopicId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(TopicCapacityAccess.TopicNotFound);

        var result = await _handler.HandleAsync(new SetTopicCapacityCommand(TopicId, 2));

        Assert.That(result.Status, Is.EqualTo(SetTopicCapacityStatus.TopicNotFound));
        VerifyNothingSaved();
    }

    [Test]
    public async Task HandleAsync_ReturnsCanceledWithoutSavingWhenAlreadyCanceled()
    {
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var result = await _handler.HandleAsync(
            new SetTopicCapacityCommand(TopicId, 2), cancellation.Token);

        Assert.That(result.Status, Is.EqualTo(SetTopicCapacityStatus.Canceled));
        VerifyNothingSaved();
    }

    private void VerifyNothingSaved() =>
        _repository.Verify(x => x.SaveAsync(
            It.IsAny<Guid>(), It.IsAny<TopicCapacity>(), It.IsAny<CancellationToken>()),
            Times.Never);
}
