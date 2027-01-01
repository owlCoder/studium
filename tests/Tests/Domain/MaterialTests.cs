using NUnit.Framework;
using Domain.Materials;

namespace Tests.Domain;

[TestFixture]
public sealed class MaterialTests
{
    [Test]
    public void Constructor_CreatesDraftWithNormalizedFields()
    {
        var id = Guid.NewGuid();
        var offeringId = Guid.NewGuid();

        var material = new Material(id, offeringId, "  Predavanje 1 ", "  Uvod u predmet  ");

        Assert.Multiple(() =>
        {
            Assert.That(material.Id, Is.EqualTo(id));
            Assert.That(material.CourseOfferingId, Is.EqualTo(offeringId));
            Assert.That(material.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(material.Description, Is.EqualTo("Uvod u predmet"));
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public void Constructor_AllowsMissingDescription(string description)
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", description);

        Assert.That(material.Description, Is.Empty);
    }

    // Testovi Constructor_RejectsBlankName / RejectsEmptyId / RejectsEmptyCourseOffering su
    // preseljeni u CreateMaterialHandlerTests: konstruktor više ne proverava podatke (ADR-0005),
    // pravila proverava CreateMaterialHandler pre nego što napravi materijal.

    [Test]
    public void Constructor_AcceptsSingleCharacterName()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "A", string.Empty);

        Assert.That(material.Name, Is.EqualTo("A"));
    }

    // ST-010, US-05: veza materijal → fascikla

    [Test]
    public void Constructor_WithoutFolder_MaterialIsInRoot()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty);

        Assert.That(material.FolderId, Is.EqualTo(MaterialFolder.RootId));
    }

    [Test]
    public void FolderId_StaysTheSameAfterEditPublishAndWithdraw()
    {
        var folderId = Guid.NewGuid();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty, folderId);

        material.UpdateDetails("Predavanje 2", "Opis", EditTime);
        material.Publish();
        material.Withdraw();

        Assert.That(material.FolderId, Is.EqualTo(folderId));
    }

    // ST-010, US-06: premeštanje materijala u drugu fasciklu ili u koren

    [Test]
    public void MoveToFolder_FromFolderToAnotherFolder_ChangesFolder()
    {
        var target = Guid.NewGuid();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty, Guid.NewGuid());

        material.MoveToFolder(target, sortOrder: 3);

        Assert.That(material.FolderId, Is.EqualTo(target));
        Assert.That(material.SortOrder, Is.EqualTo(3));
    }

    [Test]
    public void MoveToFolder_FromRootToFolder_ChangesFolder()
    {
        var target = Guid.NewGuid();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty);

        material.MoveToFolder(target, sortOrder: 0);

        Assert.That(material.FolderId, Is.EqualTo(target));
    }

    [Test]
    public void MoveToFolder_RootId_MovesMaterialToRoot()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty, Guid.NewGuid());

        material.MoveToFolder(MaterialFolder.RootId, sortOrder: 0);

        Assert.That(material.FolderId, Is.EqualTo(MaterialFolder.RootId));
    }

    // Premeštanje ne menja identifikator materijala (poslovno pravilo ST-010), pa ni ostala polja.
    [Test]
    public void MoveToFolder_DoesNotChangeOtherFields()
    {
        var id = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var material = new Material(id, offeringId, "Naziv", "Opis", Guid.NewGuid());
        material.UpdateDetails("Naziv", "Opis", EditTime);
        material.Publish();

        material.MoveToFolder(Guid.NewGuid(), sortOrder: 0);

        Assert.Multiple(() =>
        {
            Assert.That(material.Id, Is.EqualTo(id));
            Assert.That(material.CourseOfferingId, Is.EqualTo(offeringId));
            Assert.That(material.Name, Is.EqualTo("Naziv"));
            Assert.That(material.Description, Is.EqualTo("Opis"));
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
            Assert.That(material.LastModifiedAt, Is.EqualTo(EditTime));
        });
    }

    // ST-009, US-02: izmena naziva i opisa i vreme poslednje izmene

    private static readonly DateTimeOffset EditTime =
        new(2026, 11, 10, 10, 0, 0, TimeSpan.Zero);

    [Test]
    public void UpdateDetails_ChangesAndTrimsNameAndDescription()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Staro", "Stari opis");

        material.UpdateDetails("  Novo ime ", "  Novi opis ", EditTime);

        Assert.Multiple(() =>
        {
            Assert.That(material.Name, Is.EqualTo("Novo ime"));
            Assert.That(material.Description, Is.EqualTo("Novi opis"));
        });
    }

    [Test]
    public void Constructor_NewMaterialHasNoLastModifiedTime()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);

        Assert.That(material.LastModifiedAt, Is.Null);
    }

    [Test]
    public void UpdateDetails_StoresLastModifiedTime()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Staro", string.Empty);

        material.UpdateDetails("Novo", string.Empty, EditTime);

        Assert.That(material.LastModifiedAt, Is.EqualTo(EditTime));
    }

    [Test]
    public void UpdateDetails_RepeatedEditOverwritesLastModifiedTime()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Staro", string.Empty);
        var later = EditTime.AddMinutes(5);

        material.UpdateDetails("Prvo", string.Empty, EditTime);
        material.UpdateDetails("Drugo", string.Empty, later);

        Assert.That(material.LastModifiedAt, Is.EqualTo(later));
    }

    [Test]
    public void UpdateDetails_StoresLastModifiedTimeInUtc()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Staro", string.Empty);
        var localTime = new DateTimeOffset(2026, 11, 10, 11, 0, 0, TimeSpan.FromHours(1));

        material.UpdateDetails("Novo", string.Empty, localTime);

        Assert.Multiple(() =>
        {
            Assert.That(material.LastModifiedAt!.Value.Offset, Is.EqualTo(TimeSpan.Zero));
            Assert.That(material.LastModifiedAt, Is.EqualTo(EditTime));
        });
    }

    // Pravila izmene (prazan naziv, nezadato vreme) proverava UpdateMaterialDetailsHandler
    // (ADR-0005), pa su ti testovi u UpdateMaterialDetailsHandlerTests.

    [Test]
    public void UpdateDetails_DoesNotChangeIdentityOfferingOrPublicationState()
    {
        var id = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var material = new Material(id, offeringId, "Staro", string.Empty);

        material.UpdateDetails("Novo", "Opis", EditTime);

        Assert.Multiple(() =>
        {
            Assert.That(material.Id, Is.EqualTo(id));
            Assert.That(material.CourseOfferingId, Is.EqualTo(offeringId));
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        });
    }

    [TestCase("")]
    [TestCase("   ")]
    public void UpdateDetails_AllowsClearingDescription(string description)
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", "Opis");

        material.UpdateDetails("Naziv", description, EditTime);

        Assert.That(material.Description, Is.Empty);
    }

    [Test]
    public void UpdateDetails_AcceptsSingleCharacterName()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);

        material.UpdateDetails("B", string.Empty, EditTime);

        Assert.That(material.Name, Is.EqualTo("B"));
    }

    // ST-009, US-08: objava materijala (nacrt → objavljen)

    [Test]
    public void Publish_ChangesDraftToPublished()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);

        material.Publish();

        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    // Objava materijala koji nije nacrt odbija se u PublishMaterialHandler (kod materijal.nije_nacrt),
    // pa je taj test u PublishMaterialHandlerTests.

    [Test]
    public void EmptyConstructor_CreatesFallbackWithoutIdentityAndWithEmptyTexts()
    {
        var material = new Material();

        Assert.Multiple(() =>
        {
            Assert.That(material.Id, Is.EqualTo(Guid.Empty));
            Assert.That(material.CourseOfferingId, Is.EqualTo(Guid.Empty));
            Assert.That(material.Name, Is.Empty);
            Assert.That(material.Description, Is.Empty);
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
            Assert.That(material.LastModifiedAt, Is.Null);
        });
    }

    [Test]
    public void Publish_DoesNotChangeOtherFields()
    {
        var id = Guid.NewGuid();
        var offeringId = Guid.NewGuid();
        var material = new Material(id, offeringId, "Naziv", "Opis");

        material.Publish();

        Assert.Multiple(() =>
        {
            Assert.That(material.Id, Is.EqualTo(id));
            Assert.That(material.CourseOfferingId, Is.EqualTo(offeringId));
            Assert.That(material.Name, Is.EqualTo("Naziv"));
            Assert.That(material.Description, Is.EqualTo("Opis"));
            Assert.That(material.LastModifiedAt, Is.Null);
        });
    }

    // --- Mesto u fascikli (ST-010, US-09) ---

    [Test]
    public void Reordered_ChangesOnlyPlaceOfCopy()
    {
        var folderId = Guid.NewGuid();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", "Opis", folderId);
        material.UpdateDetails("Naziv", "Opis", EditTime);
        material.Publish();

        var reordered = material.Reordered(4);

        Assert.Multiple(() =>
        {
            Assert.That(material.SortOrder, Is.Zero);
            Assert.That(reordered.SortOrder, Is.EqualTo(4));
            Assert.That(reordered.Id, Is.EqualTo(material.Id));
            Assert.That(reordered.CourseOfferingId, Is.EqualTo(material.CourseOfferingId));
            Assert.That(reordered.FolderId, Is.EqualTo(folderId));
            Assert.That(reordered.Name, Is.EqualTo("Naziv"));
            Assert.That(reordered.Description, Is.EqualTo("Opis"));
            Assert.That(reordered.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
            Assert.That(reordered.LastModifiedAt, Is.EqualTo(EditTime));
            Assert.That(reordered.Version, Is.EqualTo(material.Version));
        });
    }

    // --- Broj verzije (za istovremene izmene) ---

    [Test]
    public void Version_NewMaterial_IsZeroAndModelChangesKeepIt()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);

        material.UpdateDetails("Drugo", string.Empty, EditTime);
        material.Publish();
        material.Withdraw();
        material.MoveToFolder(Guid.NewGuid(), sortOrder: 0);

        Assert.That(material.Version, Is.Zero);
    }

    [Test]
    public void CopyWithNextVersion_IncreasesVersionOfCopyOnly()
    {
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", "Opis");

        var next = material.CopyWithNextVersion();
        var afterNext = next.CopyWithNextVersion();

        Assert.Multiple(() =>
        {
            Assert.That(material.Version, Is.Zero);
            Assert.That(next.Version, Is.EqualTo(1));
            Assert.That(afterNext.Version, Is.EqualTo(2));
            Assert.That(afterNext.Copy().Version, Is.EqualTo(2));
            Assert.That(afterNext.Id, Is.EqualTo(material.Id));
            Assert.That(afterNext.Name, Is.EqualTo("Naziv"));
        });
    }

    // --- Kopija (za memorijsko skladište) ---

    [Test]
    public void Copy_HasSameDataAndDoesNotShareChanges()
    {
        var folderId = Guid.NewGuid();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", "Opis", folderId);
        material.UpdateDetails("Naziv", "Opis", EditTime);
        material.Publish();

        var copy = material.Copy();
        material.UpdateDetails("Drugo", string.Empty, EditTime.AddDays(1));
        material.Withdraw();
        material.MoveToFolder(MaterialFolder.RootId, sortOrder: 0);

        Assert.Multiple(() =>
        {
            Assert.That(copy.Id, Is.EqualTo(material.Id));
            Assert.That(copy.CourseOfferingId, Is.EqualTo(material.CourseOfferingId));
            Assert.That(copy.Name, Is.EqualTo("Naziv"));
            Assert.That(copy.Description, Is.EqualTo("Opis"));
            Assert.That(copy.LastModifiedAt, Is.EqualTo(EditTime));
            Assert.That(copy.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
            Assert.That(copy.FolderId, Is.EqualTo(folderId));
        });
    }
}
