using Application.Courses;
using Domain.Courses;
using Infrastructure.Courses;
using NUnit.Framework;

namespace Tests.Infrastructure.Courses;

[TestFixture]
public sealed class InMemoryCourseManagementRepositoryTests
{
    [Test]
    public async Task UpdateAsync_PersistsChangesInSharedStore()
    {
        var store = new InMemoryCourseStore();

        var creationRepository =
            new InMemoryCourseCreationRepository(store);

        var managementRepository =
            new InMemoryCourseManagementRepository(store);

        var original = new Course(
            Guid.NewGuid(),
            "ERS-1",
            "Stari naziv",
            "Stari opis");

        await creationRepository.AddAsync(original);

        var course = await managementRepository.GetByIdAsync(original.Id);

        Assert.That(course, Is.Not.Null);

        course!.Update(
            "ERS-2",
            "Novi naziv",
            "Novi opis",
            new NoActiveOfferings());

        await managementRepository.UpdateAsync(course);

        var saved = await managementRepository.GetByIdAsync(original.Id);

        Assert.That(saved!.Code, Is.EqualTo("ERS-2"));
        Assert.That(saved.Name, Is.EqualTo("Novi naziv"));
        Assert.That(saved.Description, Is.EqualTo("Novi opis"));

        Assert.That(
            await creationRepository.ExistsByCodeAsync("ERS-2"),
            Is.True);
    }

    [Test]
    public async Task GetByIdAsync_ReturnsCopy_NotStoredInstance()
    {
        var course = new Course(
            Guid.NewGuid(),
            "ERS-1",
            "Stari naziv",
            "Stari opis");

        var store = new InMemoryCourseStore();

        var creationRepository =
            new InMemoryCourseCreationRepository(store);

        var managementRepository =
            new InMemoryCourseManagementRepository(store);

        await creationRepository.AddAsync(course);

        var loaded = await managementRepository.GetByIdAsync(course.Id);

        Assert.That(loaded, Is.Not.SameAs(course));

        loaded!.Update(
            "ERS-1",
            "Promenjen naziv",
            "Promenjen opis",
            new NoActiveOfferings());

        var unchanged = await managementRepository.GetByIdAsync(course.Id);

        Assert.That(unchanged!.Name, Is.EqualTo("Stari naziv"));
        Assert.That(unchanged.Description, Is.EqualTo("Stari opis"));
    }

    [Test]
    public async Task UpdateAsync_RejectsDuplicateCode_AndKeepsPreviousValue()
    {
        var store = new InMemoryCourseStore();

        var creationRepository =
            new InMemoryCourseCreationRepository(store);

        var managementRepository =
            new InMemoryCourseManagementRepository(store);

        var first = new Course(
            Guid.NewGuid(),
            "ERS-1",
            "Prvi predmet",
            "Opis 1");

        var second = new Course(
            Guid.NewGuid(),
            "ERS-2",
            "Drugi predmet",
            "Opis 2");

        await creationRepository.AddAsync(first);
        await creationRepository.AddAsync(second);

        var loaded = await managementRepository.GetByIdAsync(second.Id);

        loaded!.Update(
            "ERS-1",
            "Izmenjen naziv",
            "Izmenjen opis",
            new NoActiveOfferings());

        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await managementRepository.UpdateAsync(loaded));

        var unchanged = await managementRepository.GetByIdAsync(second.Id);

        Assert.That(unchanged!.Code, Is.EqualTo("ERS-2"));
        Assert.That(unchanged.Name, Is.EqualTo("Drugi predmet"));
    }

    [Test]
    public void GetByIdAsync_RespectsCancellation()
    {
        var repository =
            new InMemoryCourseManagementRepository(new InMemoryCourseStore());

        using var cancellation = new CancellationTokenSource();

        cancellation.Cancel();

        Assert.ThrowsAsync<OperationCanceledException>(
            async () => await repository.GetByIdAsync(
                Guid.NewGuid(),
                cancellation.Token));
    }

    private sealed class NoActiveOfferings : ICourseOfferingLookup
    {
        public bool HasActiveOfferings(Guid courseId)
        {
            return false;
        }
    }
}
