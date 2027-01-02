using Domain.Entities;
using Infrastructure;
using NUnit.Framework;

namespace Tests.Application;

[TestFixture]
public class GroupDomainTests
{
    [Test]
    public void Rename_TrimsName()
    {
        var group = new Group { Id = Guid.NewGuid(), Name = "Stari" };

        var result = group.Rename("  Novi  ");

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(group.Name, Is.EqualTo("Novi"));
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("   ")]
    public void Rename_BlankName_ReturnsError_AndKeepsName(string? name)
    {
        var group = new Group { Id = Guid.NewGuid(), Name = "Stari" };

        var result = group.Rename(name!);

        Assert.That(result.IsSuccess, Is.False);
        Assert.That(result.Error!.Code, Is.EqualTo(GroupErrors.InvalidCode));
        Assert.That(group.Name, Is.EqualTo("Stari"));
    }
}

[TestFixture]
public class GroupRepositoryEditingTests
{
    private static readonly Guid CourseA = Guid.NewGuid();
    private static readonly Guid CourseB = Guid.NewGuid();

    private static Group NewGroup(string name, Guid course) =>
        new() { Id = Guid.NewGuid(), Name = name, Type = GroupType.Predavanja, CourseId = course };

    [Test]
    public async Task ListByCourse_FiltersByCourse_AndOrdersByName()
    {
        var b = NewGroup("B", CourseA);
        var a = NewGroup("A", CourseA);
        var other = NewGroup("C", CourseB);
        var repository = new InMemoryGroupRepository(new[] { b, other, a });

        var result = await repository.ListByCourseAsync(CourseA, CancellationToken.None);

        Assert.That(result.Select(g => g.Name), Is.EqualTo(new[] { "A", "B" }));
    }

    [Test]
    public async Task Update_ReplacesStoredGroup_AndReportsMissing()
    {
        var group = NewGroup("Staro", CourseA);
        var repository = new InMemoryGroupRepository(new[] { group });

        var replacement = new Group { Id = group.Id, Name = "Novo", Type = group.Type, CourseId = group.CourseId };

        Assert.That(await repository.UpdateAsync(replacement, CancellationToken.None), Is.True);
        Assert.That((await repository.GetByIdAsync(group.Id, CancellationToken.None))!.Name, Is.EqualTo("Novo"));
        Assert.That(await repository.UpdateAsync(NewGroup("Nepoznata", CourseA), CancellationToken.None), Is.False);
    }

    [Test]
    public async Task Delete_RemovesGroup_AndReportsMissing()
    {
        var group = NewGroup("Za brisanje", CourseA);
        var repository = new InMemoryGroupRepository(new[] { group });

        Assert.That(await repository.DeleteAsync(group.Id, CancellationToken.None), Is.True);
        Assert.That(await repository.GetByIdAsync(group.Id, CancellationToken.None), Is.Null);
        Assert.That(await repository.DeleteAsync(group.Id, CancellationToken.None), Is.False);
    }
}
