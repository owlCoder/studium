using Domain.Materials;
using NUnit.Framework;

namespace Tests.Domain;

/// <summary>
/// Promena mesta fascikle u modelu (ST-010, US-09): menja se samo redosled, a identifikator,
/// izvođenje, nadređena fascikla i naziv ostaju isti.
/// Da je mesto slobodno ne proverava model, nego skladište.
/// </summary>
[TestFixture]
public sealed class MaterialFolderReorderTests
{
    private static MaterialFolder Folder(Guid parentId = default) =>
        new(Guid.NewGuid(), Guid.NewGuid(), parentId, "Vežbe", 3);

    [Test]
    public void Reordered_ChangesOnlyTheSortOrder()
    {
        var original = Folder(parentId: Guid.NewGuid());

        var reordered = original.Reordered(1);

        Assert.Multiple(() =>
        {
            Assert.That(reordered.SortOrder, Is.EqualTo(1));
            Assert.That(reordered.Id, Is.EqualTo(original.Id));
            Assert.That(reordered.CourseOfferingId, Is.EqualTo(original.CourseOfferingId));
            Assert.That(reordered.ParentFolderId, Is.EqualTo(original.ParentFolderId));
            Assert.That(reordered.Name, Is.EqualTo(original.Name));
        });
    }

    [Test]
    public void Reordered_DoesNotChangeOriginal()
    {
        var original = Folder();

        original.Reordered(1);

        Assert.That(original.SortOrder, Is.EqualTo(3));
    }

    [Test]
    public void Reordered_KeepsRootFolderInRoot()
    {
        Assert.That(Folder().Reordered(1).ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
    }
}
