using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Premeštanje materijala u drugu fasciklu ili u koren izvođenja (ST-010, US-06):
/// odredište, pravo pristupa (ST-005) i greške kao MaterialResult (ADR-0005).
/// Odbijen zahtev ne menja fasciklu materijala.
/// </summary>
[TestFixture]
public sealed class MoveMaterialToFolderHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;
    private MoveMaterialToFolderHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _materials = new InMemoryMaterialRepository();
        _folders = new InMemoryMaterialFolderRepository();
        _handler = new MoveMaterialToFolderHandler(_materials, _folders, Staff());
    }

    private static InMemoryOfferingStaffChecker Staff() => new([(TeacherId, OfferingId)]);

    private async Task<MaterialFolder> AddFolderAsync(
        string name, int sortOrder = 0, Guid? parentId = null, Guid? offeringId = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private async Task<Material> AddMaterialAsync(Guid? folderId = null, Guid? offeringId = null)
    {
        var material = new Material(Guid.NewGuid(), offeringId ?? OfferingId, "Vežbe 1", "Opis", folderId);
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private async Task<Guid?> FolderOfAsync(Material material) =>
        (await _materials.GetByIdAsync(material.Id)).Value.FolderId;

    private static MoveMaterialToFolderCommand Command(Material material, Guid? targetFolderId, Guid? userId = null) =>
        new(userId ?? TeacherId, material.Id, targetFolderId);

    private static void AssertFailure(MaterialResult<Unit> result, string code, string message) =>
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
        });

    // --- Premeštanje u drugu fasciklu ili u koren ---

    [Test]
    public async Task HandleAsync_MovesMaterialFromFolderToAnotherFolder()
    {
        var from = await AddFolderAsync("Predavanja", 0);
        var to = await AddFolderAsync("Vežbe", 1);
        var material = await AddMaterialAsync(from.Id);

        var result = await _handler.HandleAsync(Command(material, to.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await FolderOfAsync(material), Is.EqualTo(to.Id));
    }

    [Test]
    public async Task HandleAsync_MovesMaterialFromRootToFolder()
    {
        var to = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, to.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await FolderOfAsync(material), Is.EqualTo(to.Id));
    }

    [Test]
    public async Task HandleAsync_MovesMaterialFromFolderToRoot()
    {
        var from = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(from.Id);

        var result = await _handler.HandleAsync(Command(material, targetFolderId: null));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    // Odredište može biti i podfascikla (fascikla na dubljem nivou).
    [Test]
    public async Task HandleAsync_MovesMaterialIntoSubfolder()
    {
        var parent = await AddFolderAsync("Vežbe");
        var child = await AddFolderAsync("Vežba 1", parentId: parent.Id);
        var material = await AddMaterialAsync(parent.Id);

        var result = await _handler.HandleAsync(Command(material, child.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await FolderOfAsync(material), Is.EqualTo(child.Id));
    }

    // Premeštanje ne menja identifikator materijala: struktura prikazuje isti materijal na novom mestu.
    [Test]
    public async Task HandleAsync_StructureShowsSameMaterialInNewFolder()
    {
        var from = await AddFolderAsync("Predavanja", 0);
        var to = await AddFolderAsync("Vežbe", 1);
        var material = await AddMaterialAsync(from.Id);

        await _handler.HandleAsync(Command(material, to.Id));

        var structure = await new GetMaterialStructureForStaffHandler(_materials, _folders, Staff())
            .HandleAsync(new GetMaterialStructureForStaffQuery(TeacherId, OfferingId));
        Assert.That(structure.IsSuccess, Is.True);
        var folders = structure.Value.Folders;
        Assert.Multiple(() =>
        {
            Assert.That(folders.Single(f => f.Id == from.Id).Materials, Is.Empty);
            Assert.That(folders.Single(f => f.Id == to.Id).Materials.Select(m => m.Id), Is.EqualTo(new[] { material.Id }));
            Assert.That(structure.Value.Materials, Is.Empty);
        });
    }

    // Granični slučaj: premeštanje u fasciklu u kojoj materijal već jeste ne menja ništa i nije greška.
    [Test]
    public async Task HandleAsync_MoveToCurrentFolder_Succeeds()
    {
        var folder = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(folder.Id);

        var result = await _handler.HandleAsync(Command(material, folder.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await FolderOfAsync(material), Is.EqualTo(folder.Id));
    }

    // --- Odredišna fascikla ---

    [Test]
    public async Task HandleAsync_UnknownTargetFolder_ReturnsNotFoundAndChangesNothing()
    {
        var from = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync(from.Id);

        var result = await _handler.HandleAsync(Command(material, Guid.NewGuid()));

        AssertFailure(result, "fascikla.nije_pronadjena", "Odredišna fascikla ne postoji.");
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    // --- Fascikla drugog izvođenja (US-06, druga stavka) ---

    // Greška je ista kao za nepostojeću fasciklu, da odgovor ne otkriva tuđu fasciklu (kao US-02).
    [Test]
    public async Task HandleAsync_FolderOfAnotherOffering_IsRejectedAndChangesNothing()
    {
        var from = await AddFolderAsync("Predavanja");
        var foreign = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);
        var material = await AddMaterialAsync(from.Id);

        var result = await _handler.HandleAsync(Command(material, foreign.Id));

        AssertFailure(result, "fascikla.nije_pronadjena", "Odredišna fascikla ne postoji.");
        Assert.That(await FolderOfAsync(material), Is.EqualTo(from.Id));
    }

    // Granični slučaj: ni fascikla istog naziva i nivoa na drugom izvođenju nije dozvoljeno odredište.
    [Test]
    public async Task HandleAsync_SameNamedFolderOfAnotherOffering_IsRejected()
    {
        await AddFolderAsync("Vežbe");
        var foreign = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, foreign.Id));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    // Podfascikla drugog izvođenja se takođe odbija: proverava se izvođenje same odredišne fascikle.
    [Test]
    public async Task HandleAsync_SubfolderOfAnotherOffering_IsRejected()
    {
        var foreignParent = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);
        var foreignChild = await AddFolderAsync("Vežba 1", parentId: foreignParent.Id, offeringId: OtherOfferingId);
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, foreignChild.Id));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    // Osoblje oba izvođenja i dalje ne može da premesti materijal u fasciklu drugog izvođenja:
    // pravilo je o strukturi, ne o pravu korisnika.
    [Test]
    public async Task HandleAsync_StaffOfBothOfferings_StillCannotMoveToOtherOfferingFolder()
    {
        var foreign = await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);
        var material = await AddMaterialAsync();
        var handler = new MoveMaterialToFolderHandler(
            _materials,
            _folders,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId), (TeacherId, OtherOfferingId)]));

        var result = await handler.HandleAsync(Command(material, foreign.Id));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    // Granični slučaj: prazan identifikator fascikle nije koren, nego nepostojeća fascikla.
    [Test]
    public async Task HandleAsync_EmptyTargetFolderId_ReturnsNotFound()
    {
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, Guid.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    // Koren uvek postoji, pa se skladište fascikli i ne pita.
    [Test]
    public async Task HandleAsync_MoveToRoot_DoesNotLookUpFolder()
    {
        var material = await AddMaterialAsync(Guid.NewGuid());
        var folders = new Mock<IMaterialFolderRepository>();
        var handler = new MoveMaterialToFolderHandler(_materials, folders.Object, Staff());

        var result = await handler.HandleAsync(Command(material, targetFolderId: null));

        Assert.That(result.IsSuccess, Is.True);
        folders.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Postojanje materijala i pravo pristupa (ST-005) ---

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFound()
    {
        var folder = await AddFolderAsync("Vežbe");

        var result = await _handler.HandleAsync(new MoveMaterialToFolderCommand(TeacherId, Guid.NewGuid(), folder.Id));

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal ne postoji.");
    }

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, folder.Id, userId: Guid.NewGuid()));

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može premestiti materijal.");
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    // Pravo se proverava nad izvođenjem materijala, pa osoblje drugog izvođenja ne može da premesti tuđi materijal.
    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOffering()
    {
        var material = await AddMaterialAsync(offeringId: OtherOfferingId);

        var result = await _handler.HandleAsync(Command(material, targetFolderId: null));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserWithoutAskingStaffChecker()
    {
        var material = await AddMaterialAsync();
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new MoveMaterialToFolderHandler(_materials, _folders, checker.Object);

        var result = await handler.HandleAsync(Command(material, targetFolderId: null, userId: Guid.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Korisnik bez prava ne saznaje ni da li odredišna fascikla postoji.
    [Test]
    public async Task HandleAsync_ChecksAccessBeforeLookingUpFolder()
    {
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, Guid.NewGuid(), userId: Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
    }

    // --- Otkazivanje i greške repozitorijuma ---

    [Test]
    public async Task HandleAsync_CanceledRequestChangesNothing()
    {
        var folder = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync();

        var result = await _handler.HandleAsync(Command(material, folder.Id), new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(await FolderOfAsync(material), Is.Null);
    }

    [Test]
    public async Task HandleAsync_PassesFolderLookupFailureUpwardWithoutSaving()
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Vežbe 1", null);
        var materials = new Mock<IMaterialRepository>();
        materials
            .Setup(x => x.GetByIdAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Success(material));
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new MaterialFolder()));
        var handler = new MoveMaterialToFolderHandler(materials.Object, folders.Object, Staff());

        var result = await handler.HandleAsync(Command(material, Guid.NewGuid()));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        materials.Verify(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_PassesUpdateFailureUpward()
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Vežbe 1", null);
        var materials = new Mock<IMaterialRepository>();
        materials
            .Setup(x => x.GetByIdAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Success(material));
        materials
            .Setup(x => x.UpdateAsync(material, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("materijal.nije_pronadjen", "Nema ga.", new Unit()));
        var handler = new MoveMaterialToFolderHandler(materials.Object, _folders, Staff());

        var result = await handler.HandleAsync(Command(material, targetFolderId: null));

        AssertFailure(result, "materijal.nije_pronadjen", "Nema ga.");
    }
}
