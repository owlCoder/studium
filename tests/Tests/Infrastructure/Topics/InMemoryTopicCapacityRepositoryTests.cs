using Domain.Topics;
using Infrastructure.Topics;
using NUnit.Framework;

namespace Tests.Infrastructure.Topics;

[TestFixture]
public sealed class InMemoryTopicCapacityRepositoryTests
{
    private static TopicCapacity Capacity(int value) =>
        TopicCapacity.TryCreate(value).Value!;

    [Test]
    public async Task GetAsync_FailsWhenNothingSaved()
    {
        var repository = new InMemoryTopicCapacityRepository();

        var result = await repository.GetAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Value, Is.Null);
        });
    }

    [Test]
    public async Task SaveAsync_ThenGetAsync_ReturnsSavedCapacity()
    {
        var repository = new InMemoryTopicCapacityRepository();
        var topicId = Guid.NewGuid();

        await repository.SaveAsync(topicId, Capacity(2));
        var result = await repository.GetAsync(topicId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value!.Value, Is.EqualTo(2));
        });
    }

    [Test]
    public async Task SaveAsync_ReplacesPreviousCapacityForSameTopic()
    {
        var repository = new InMemoryTopicCapacityRepository();
        var topicId = Guid.NewGuid();

        await repository.SaveAsync(topicId, Capacity(2));
        await repository.SaveAsync(topicId, Capacity(5));

        Assert.That((await repository.GetAsync(topicId)).Value!.Value, Is.EqualTo(5));
    }

    [Test]
    public async Task SaveAsync_KeepsTopicsIndependent()
    {
        var repository = new InMemoryTopicCapacityRepository();
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        await repository.SaveAsync(first, Capacity(1));
        await repository.SaveAsync(second, Capacity(3));

        var firstResult = await repository.GetAsync(first);
        var secondResult = await repository.GetAsync(second);

        Assert.Multiple(() =>
        {
            Assert.That(firstResult.Value!.Value, Is.EqualTo(1));
            Assert.That(secondResult.Value!.Value, Is.EqualTo(3));
        });
    }
}
