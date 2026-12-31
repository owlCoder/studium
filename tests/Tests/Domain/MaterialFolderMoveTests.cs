using Domain.Materials;
using NUnit.Framework;

namespace Tests.Domain;

/// <summary>
/// Premeštanje fascikle u modelu (ST-010, US-08): menja se samo nadređena fascikla i mesto,
/// a pravilo strukture prepoznaje odredište koje bi napravilo ciklus.
/// </summary>
[TestFixture]
public sealed class MaterialFolderMoveTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    // Vežbe > Vežba 1 > Rešenja, i Predavanja u korenu.
    private static readonly MaterialFolder Exercises = Folder("Vežbe", MaterialFolder.RootId);
    private static readonly MaterialFolder Exercise1 = Folder("Vežba 1", Exercises.Id);
    private static readonly MaterialFolder Solutions = Folder("Rešenja", Exercise1.Id);
    private static readonly MaterialFolder Lectures = Folder("Predavanja", MaterialFolder.RootId);
    private static readonly MaterialFolder[] All = [Exercises, Exercise1, Solutions, Lectures];

    private static MaterialFolder Folder(string name, Guid parentId) =>
        new(Guid.NewGuid(), OfferingId, parentId, name, 0);

    [Test]
    public void MovedTo_ChangesOnlyParentAndSortOrder()
    {
        var moved = Exercise1.MovedTo(Lectures.Id, 4);

        Assert.Multiple(() =>
        {
            Assert.That(moved.ParentFolderId, Is.EqualTo(Lectures.Id));
            Assert.That(moved.SortOrder, Is.EqualTo(4));
            Assert.That(moved.Id, Is.EqualTo(Exercise1.Id));
            Assert.That(moved.CourseOfferingId, Is.EqualTo(OfferingId));
            Assert.That(moved.Name, Is.EqualTo("Vežba 1"));
            Assert.That(Exercise1.ParentFolderId, Is.EqualTo(Exercises.Id));
        });
    }

    [Test]
    public void IsSelfOrDescendant_SelfChildAndGrandchild_IsTrue()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MaterialFolderHierarchy.IsSelfOrDescendant(All, Exercises.Id, Exercises.Id), Is.True);
            Assert.That(MaterialFolderHierarchy.IsSelfOrDescendant(All, Exercises.Id, Exercise1.Id), Is.True);
            Assert.That(MaterialFolderHierarchy.IsSelfOrDescendant(All, Exercises.Id, Solutions.Id), Is.True);
        });
    }

    [Test]
    public void IsSelfOrDescendant_RootParentAndOtherBranch_IsFalse()
    {
        Assert.Multiple(() =>
        {
            Assert.That(MaterialFolderHierarchy.IsSelfOrDescendant(All, Exercise1.Id, MaterialFolder.RootId), Is.False);
            Assert.That(MaterialFolderHierarchy.IsSelfOrDescendant(All, Exercise1.Id, Exercises.Id), Is.False);
            Assert.That(MaterialFolderHierarchy.IsSelfOrDescendant(All, Exercise1.Id, Lectures.Id), Is.False);
        });
    }

    // Neispravni podaci (ciklus koji već postoji) ne smeju da zaustave program u beskonačnoj petlji.
    [Test]
    public void IsSelfOrDescendant_DataAlreadyContainsCycle_Finishes()
    {
        var firstId = Guid.NewGuid();
        var second = Folder("B", firstId);
        var first = new MaterialFolder(firstId, OfferingId, second.Id, "A", 0);

        Assert.That(
            MaterialFolderHierarchy.IsSelfOrDescendant([first, second, Lectures], Lectures.Id, firstId),
            Is.False);
    }
}
