using Domain.Topics;
using NUnit.Framework;

namespace Tests.Domain;

[TestFixture]
public sealed class TopicCapacityTests
{
    [TestCase(1)]
    [TestCase(2)]
    [TestCase(100)]
    [TestCase(int.MaxValue)]
    public void TryCreate_AcceptsPositiveValues(int value)
    {
        var result = TopicCapacity.TryCreate(value);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value!.Value, Is.EqualTo(value));
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(int.MinValue)]
    public void TryCreate_RejectsValuesBelowOne(int value)
    {
        var result = TopicCapacity.TryCreate(value);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.False);
            Assert.That(result.Value, Is.Null);
            Assert.That(result.Error, Is.Not.Empty);
        });
    }
}
