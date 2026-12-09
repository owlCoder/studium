using NUnit.Framework;
using Domain.Courses;
using Infrastructure.Courses;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class InMemoryCourseReaderTests
{
    [Test]
    public async Task ListAsync_ReturnsSeededCourses()
    {
        var expected = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
        var reader = new InMemoryCourseReader(new[] { expected });

        var result = await reader.ListAsync();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Id, Is.EqualTo(expected.Id));
    }

    [Test]
    public void ListAsync_RespectsCancellation()
    {
        var reader = new InMemoryCourseReader(Array.Empty<Course>());
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.That(
            () => reader.ListAsync(source.Token),
            Throws.TypeOf<OperationCanceledException>());
    }

    [Test]
    public async Task FindByIdAsync_ReturnsCourse_WhenExists()
    {
        var expected = new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera");
        var other = new Course(Guid.NewGuid(), "OIB", "Bezbednost");
        var reader = new InMemoryCourseReader(new[] { other, expected });

        var result = await reader.FindByIdAsync(expected.Id);

        Assert.That(result, Is.SameAs(expected));
    }

    [Test]
    public async Task FindByIdAsync_ReturnsNull_WhenMissing()
    {
        var reader = new InMemoryCourseReader(
            new[] { new Course(Guid.NewGuid(), "ERS", "Elementi razvoja softvera") });

        var result = await reader.FindByIdAsync(Guid.NewGuid());

        Assert.That(result, Is.Null);
    }

    [Test]
    public void FindByIdAsync_RespectsCancellation()
    {
        var reader = new InMemoryCourseReader(Array.Empty<Course>());
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.That(
            () => reader.FindByIdAsync(Guid.NewGuid(), source.Token),
            Throws.TypeOf<OperationCanceledException>());
    }
}
