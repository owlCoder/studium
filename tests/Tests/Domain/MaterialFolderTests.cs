using NUnit.Framework;
using Domain.Materials;

namespace Tests.Domain;

/// <summary>
/// Model fascikle nastavnih materijala (ST-010, US-01).
/// Odbijanje praznog naziva nije ovde: model ne proverava podatke (ADR-0005),
/// pa ti testovi pripadaju handleru za kreiranje fascikle.
/// </summary>
[TestFixture]
public sealed class MaterialFolderTests
{
    [Test]
    public void Constructor_StoresFieldsAndTrimsName()
    {
        var id = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var parentId = Guid.NewGuid();

        var folder = new MaterialFolder(id, offeringId, parentId, "  Vežba 1 ", 2);

        Assert.Multiple(() =>
        {
            Assert.That(folder.Id, Is.EqualTo(id));
            Assert.That(folder.CourseOfferingId, Is.EqualTo(offeringId));
            Assert.That(folder.ParentFolderId, Is.EqualTo(parentId));
            Assert.That(folder.Name, Is.EqualTo("Vežba 1"));
            Assert.That(folder.SortOrder, Is.EqualTo(2));
        });
    }

    // Vrednost je deo HTTP ugovora: klijent je šalje kao folderId za koren izvođenja.
    [Test]
    public void RootId_IsEmptyGuid()
    {
        Assert.That(MaterialFolder.RootId, Is.EqualTo(Guid.Empty));
    }

    [Test]
    public void Constructor_WithoutParent_CreatesRootFolder()
    {
        var folder = new MaterialFolder(Guid.NewGuid(), Guid.NewGuid(), MaterialFolder.RootId, "Vežbe", 0);

        Assert.That(folder.ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
    }

    [Test]
    public void Constructor_AcceptsSingleCharacterNameAndFirstPosition()
    {
        var folder = new MaterialFolder(Guid.NewGuid(), Guid.NewGuid(), MaterialFolder.RootId, "A", 0);

        Assert.Multiple(() =>
        {
            Assert.That(folder.Name, Is.EqualTo("A"));
            Assert.That(folder.SortOrder, Is.Zero);
        });
    }

    [TestCase("Vežbe", true)]
    [TestCase("  vežbe ", true)]
    [TestCase("VEŽBE", true)]
    [TestCase("Vežbe 1", false)]
    [TestCase("", false)]
    public void HasName_IgnoresCaseAndSurroundingSpaces(string name, bool expected)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), Guid.NewGuid(), MaterialFolder.RootId, "Vežbe", 0);

        Assert.That(folder.HasName(name), Is.EqualTo(expected));
    }

    [Test]
    public void EmptyConstructor_CreatesFallbackWithoutIdentityAndWithEmptyName()
    {
        var folder = new MaterialFolder();

        Assert.Multiple(() =>
        {
            Assert.That(folder.Id, Is.EqualTo(Guid.Empty));
            Assert.That(folder.CourseOfferingId, Is.EqualTo(Guid.Empty));
            Assert.That(folder.ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
            Assert.That(folder.Name, Is.Empty);
            Assert.That(folder.SortOrder, Is.Zero);
        });
    }
}
