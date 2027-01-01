using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Preimenovanje fascikle (ST-010, preimenovanje foldera): naziv, pravo pristupa (ST-005), veze koje ostaju
/// ispravne i greške kao MaterialResult (ADR-0005). Odbijen zahtev ništa ne menja.
/// </summary>
[TestFixture]
public sealed class RenameMaterialFolderHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private InMemoryMaterialStore _store = null!;
    private InMemoryMaterialFolderRepository _repository = null!;
    private RenameMaterialFolderHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryMaterialStore();
        _repository = new InMemoryMaterialFolderRepository(_store);
        _handler = new RenameMaterialFolderHandler(_repository, Staff());
    }

    private static InMemoryOfferingStaffChecker Staff() => new([(TeacherId, OfferingId)]);

    private async Task<MaterialFolder> AddAsync(
        string name, int sortOrder = 0, Guid parentId = default, Guid? offeringId = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);
        Assert.That((await _repository.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private async Task<string> NameOfAsync(MaterialFolder folder) =>
        (await _repository.GetByIdAsync(folder.Id)).Value.Name;

    private static RenameMaterialFolderCommand Command(MaterialFolder folder, string name, Guid? userId = null) =>
        new(userId ?? TeacherId, folder.Id, name);

    private static void AssertFailure(MaterialResult<MaterialFolder> result, string code, string message) =>
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
        });

    // --- Preimenovanje ---

    [Test]
    public async Task HandleAsync_RenamesFolderAndTrimsName()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, "  Laboratorija "));

        Assert.That(result.IsSuccess, Is.True);
        Assert.Multiple(async () =>
        {
            Assert.That(result.Value.Name, Is.EqualTo("Laboratorija"));
            Assert.That(await NameOfAsync(folder), Is.EqualTo("Laboratorija"));
        });
    }

    [Test]
    public async Task HandleAsync_KeepsIdentityParentAndPosition()
    {
        var parent = await AddAsync("Predavanja");
        var folder = await AddAsync("Vežbe", sortOrder: 5, parentId: parent.Id);

        var result = await _handler.HandleAsync(Command(folder, "Laboratorija"));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Id, Is.EqualTo(folder.Id));
            Assert.That(result.Value.ParentFolderId, Is.EqualTo(parent.Id));
            Assert.That(result.Value.SortOrder, Is.EqualTo(5));
            Assert.That(result.Value.CourseOfferingId, Is.EqualTo(OfferingId));
        });
    }

    // Provera da veze ka fascikli i materijalima ostaju ispravne: struktura posle preimenovanja
    // prikazuje novi naziv, a podfascikla i materijal (US-05) ostaju ispod iste fascikle.
    [Test]
    public async Task HandleAsync_StructureShowsNewNameWithSameChildren()
    {
        var materials = new InMemoryMaterialRepository(_store);
        var parent = await AddAsync("Vežbe");
        var material = new Material(Guid.NewGuid(), OfferingId, "Skripta", "", parent.Id);
        await materials.AddAsync(material);
        var child = await AddAsync("Vežba 1", parentId: parent.Id);

        await _handler.HandleAsync(Command(parent, "Laboratorija"));

        var structure = await new GetMaterialStructureForStaffHandler(materials, _repository, Staff())
            .HandleAsync(new GetMaterialStructureForStaffQuery(TeacherId, OfferingId));
        Assert.That(structure.IsSuccess, Is.True);
        var renamed = structure.Value.Folders.Single();
        Assert.Multiple(() =>
        {
            Assert.That(renamed.Id, Is.EqualTo(parent.Id));
            Assert.That(renamed.Name, Is.EqualTo("Laboratorija"));
            Assert.That(renamed.Folders.Select(f => f.Id), Is.EqualTo(new[] { child.Id }));
            Assert.That(renamed.Materials.Select(m => m.Id), Is.EqualTo(new[] { material.Id }));
            Assert.That(structure.Value.Materials, Is.Empty);
        });
    }

    // Granični slučaj: najkraći dozvoljen naziv.
    [Test]
    public async Task HandleAsync_AcceptsSingleCharacterName()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, "A"));

        Assert.That(result.Value.Name, Is.EqualTo("A"));
    }

    // Granični slučaj: isti naziv i promena samo velikih i malih slova nisu sukob sa samom sobom.
    [TestCase("Vežbe")]
    [TestCase("vežbe")]
    public async Task HandleAsync_SameNameOrCaseChangeOfSameFolder_Succeeds(string name)
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, name));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Name, Is.EqualTo(name));
    }

    // --- Naziv ---

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\t\n")]
    public async Task HandleAsync_RejectsBlankNameAndChangesNothing(string name)
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, name));

        AssertFailure(result, "fascikla.validacija", "Naziv fascikle je obavezan.");
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [TestCase("Predavanja")]
    [TestCase(" predavanja ")]
    public async Task HandleAsync_RejectsNameUsedByAnotherFolderOnSameLevel(string name)
    {
        await AddAsync("Predavanja", 0);
        var folder = await AddAsync("Vežbe", 1);

        var result = await _handler.HandleAsync(Command(folder, name));

        AssertFailure(result, "fascikla.naziv_zauzet", "Fascikla sa tim nazivom već postoji na ovom nivou.");
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task HandleAsync_AllowsNameUsedOnAnotherLevel()
    {
        var parent = await AddAsync("Predavanja", 0);
        await AddAsync("Vežbe", 0, parentId: parent.Id);
        var rootFolder = await AddAsync("Ispiti", 1);

        var result = await _handler.HandleAsync(Command(rootFolder, "Vežbe"));

        Assert.That(result.IsSuccess, Is.True);
    }

    // --- Postojanje fascikle i pravo pristupa (ST-005) ---

    [Test]
    public async Task HandleAsync_UnknownFolder_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(new RenameMaterialFolderCommand(TeacherId, Guid.NewGuid(), "Vežbe"));

        AssertFailure(result, "fascikla.nije_pronadjena", "Fascikla ne postoji.");
    }

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndChangesNothing()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, "Ispiti", userId: Guid.NewGuid()));

        AssertFailure(result, "fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može preimenovati fasciklu.");
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    // Pravo se proverava nad izvođenjem fascikle, pa osoblje drugog izvođenja ne može da menja tuđu fasciklu.
    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOffering()
    {
        var folder = await AddAsync("Vežbe", offeringId: OtherOfferingId);

        var result = await _handler.HandleAsync(Command(folder, "Ispiti"));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserWithoutAskingStaffChecker()
    {
        var folder = await AddAsync("Vežbe");
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new RenameMaterialFolderHandler(_repository, checker.Object);

        var result = await handler.HandleAsync(Command(folder, "Ispiti", userId: Guid.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeValidatingName()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, "   ", userId: Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
    }

    // --- Otkazivanje i greške repozitorijuma ---

    [Test]
    public async Task HandleAsync_CanceledRequestChangesNothing()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, "Ispiti"), new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(await NameOfAsync(folder), Is.EqualTo("Vežbe"));
    }

    [Test]
    public async Task HandleAsync_PassesLookupFailureUpwardWithoutRenaming()
    {
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new MaterialFolder()));
        var handler = new RenameMaterialFolderHandler(repository.Object, Staff());

        var result = await handler.HandleAsync(new RenameMaterialFolderCommand(TeacherId, Guid.NewGuid(), "Vežbe"));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        repository.Verify(x => x.RenameAsync(
            It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_PassesRenameFailureUpward()
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.GetByIdAsync(folder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Success(folder));
        repository
            .Setup(x => x.RenameAsync(folder.Id, "Ispiti", It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Failure("fascikla.naziv_zauzet", "Zauzeto.", new MaterialFolder()));
        var handler = new RenameMaterialFolderHandler(repository.Object, Staff());

        var result = await handler.HandleAsync(Command(folder, "Ispiti"));

        AssertFailure(result, "fascikla.naziv_zauzet", "Zauzeto.");
    }
}
