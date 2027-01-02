using Application.Courses;
using Domain.Courses;
using Infrastructure.Courses;
using Infrastructure.Demo;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class InMemoryCourseStoreReaderTests
{
    [Test]
    public async Task ListAsync_ReturnsCourseAddedThroughCreationRepository()
    {
        var store = new InMemoryCourseStore();
        var course = new Course(Guid.NewGuid(), "BP", "Baze podataka");
        await new InMemoryCourseCreationRepository(store).AddAsync(course);

        var result = await new InMemoryCourseStoreReader(store).ListAsync();

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].Id, Is.EqualTo(course.Id));
    }

    [Test]
    public async Task ListAsync_ReturnsEmptyList_WhenStoreIsEmpty()
    {
        var result = await new InMemoryCourseStoreReader(new InMemoryCourseStore()).ListAsync();

        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task FindByIdAsync_ReturnsCourse_WhenItExists()
    {
        var store = new InMemoryCourseStore();
        var course = new Course(Guid.NewGuid(), "BP", "Baze podataka");
        await new InMemoryCourseCreationRepository(store).AddAsync(course);

        var result = await new InMemoryCourseStoreReader(store).FindByIdAsync(course.Id);

        Assert.That(result, Is.SameAs(course));
    }

    [Test]
    public async Task FindByIdAsync_ReturnsNull_WhenCourseDoesNotExist()
    {
        var result = await new InMemoryCourseStoreReader(new InMemoryCourseStore())
            .FindByIdAsync(Guid.NewGuid());

        Assert.That(result, Is.Null);
    }

    [Test]
    public void ListAsync_Throws_WhenTokenIsCancelled()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var reader = new InMemoryCourseStoreReader(new InMemoryCourseStore());

        Assert.ThrowsAsync<OperationCanceledException>(() => reader.ListAsync(source.Token));
    }

    [Test]
    public async Task DemoStore_ContainsErsAndOibWithDemoIds()
    {
        var reader = new InMemoryCourseStoreReader(DemoData.CreateCourseStore());

        var ers = await reader.FindByIdAsync(DemoData.ErsId);
        var oib = await reader.FindByIdAsync(DemoData.OibId);

        Assert.That(ers?.Code, Is.EqualTo("ERS"));
        Assert.That(oib?.Code, Is.EqualTo("OIB"));
    }

    [Test]
    public async Task Search_FindsCourseCreatedAfterStartup()
    {
        var store = DemoData.CreateCourseStore();
        var reader = new InMemoryCourseStoreReader(store);
        await new InMemoryCourseCreationRepository(store)
            .AddAsync(new Course(Guid.NewGuid(), "BP", "Baze podataka"));

        var result = await new SearchCoursesHandler(reader).HandleAsync("baze");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value!.Select(x => x.Code), Is.EqualTo(new[] { "BP" }));
    }
}
