using Domain.Materials;
using NUnit.Framework;

namespace Tests.Domain;

/// <summary>
/// Preimenovanje fascikle u modelu (ST-010, preimenovanje foldera): menja se samo naziv, pa veze ka fascikli
/// (identifikator, nadređena fascikla, redosled) ostaju iste.
/// Odbijanje praznog naziva nije ovde: model ne proverava podatke (ADR-0005).
/// </summary>
[TestFixture]
public sealed class MaterialFolderRenameTests
{
    private static MaterialFolder Folder(string name = "Vežbe", Guid parentId = default) =>
        new(Guid.NewGuid(), Guid.NewGuid(), parentId, name, 3);

    [Test]
    public void Renamed_ChangesOnlyTheName()
    {
        var original = Folder(parentId: Guid.NewGuid());

        var renamed = original.Renamed("Laboratorijske vežbe");

        Assert.Multiple(() =>
        {
            Assert.That(renamed.Name, Is.EqualTo("Laboratorijske vežbe"));
            Assert.That(renamed.Id, Is.EqualTo(original.Id));
            Assert.That(renamed.CourseOfferingId, Is.EqualTo(original.CourseOfferingId));
            Assert.That(renamed.ParentFolderId, Is.EqualTo(original.ParentFolderId));
            Assert.That(renamed.SortOrder, Is.EqualTo(original.SortOrder));
        });
    }

    [Test]
    public void Renamed_TrimsName()
    {
        Assert.That(Folder().Renamed("  Ispiti ").Name, Is.EqualTo("Ispiti"));
    }

    [Test]
    public void Renamed_DoesNotChangeOriginal()
    {
        var original = Folder("Vežbe");

        original.Renamed("Ispiti");

        Assert.That(original.Name, Is.EqualTo("Vežbe"));
    }

    [Test]
    public void Renamed_KeepsRootFolderInRoot()
    {
        Assert.That(Folder().Renamed("Ispiti").ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
    }

    // Granični slučaj: najkraći dozvoljen naziv.
    [Test]
    public void Renamed_AcceptsSingleCharacterName()
    {
        Assert.That(Folder().Renamed("A").Name, Is.EqualTo("A"));
    }
}
