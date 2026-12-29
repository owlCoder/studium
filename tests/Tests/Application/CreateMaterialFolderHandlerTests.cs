using Moq;
using NUnit.Framework;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;

namespace Tests.Application;

/// <summary>
/// Kreiranje fascikle u korenu izvođenja (ST-010, US-01) i u nadređenoj fascikli (US-02): redosled, naziv, pravo pristupa
/// i greške kao MaterialResult (ADR-0005). Odbijen zahtev ništa ne upisuje.
/// </summary>
[TestFixture]
public sealed class CreateMaterialFolderHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid SecondOfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _repository = null!;
    private CreateMaterialFolderHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _repository = new InMemoryMaterialFolderRepository();
        _handler = new CreateMaterialFolderHandler(_repository, Staff());
    }

    private static InMemoryOfferingStaffChecker Staff() =>
        new([(TeacherId, OfferingId), (TeacherId, SecondOfferingId)]);

    private static CreateMaterialFolderCommand Command(
        string name,
        Guid? userId = null,
        Guid? offeringId = null,
        Guid parentFolderId = default) =>
        new(userId ?? TeacherId, offeringId ?? OfferingId, name, parentFolderId);

    private async Task<IReadOnlyList<MaterialFolder>> RootFoldersAsync(Guid offeringId) =>
        (await _repository.ListByParentAsync(offeringId, MaterialFolder.RootId)).Value;

    private static void AssertFailure(MaterialResult<MaterialFolder> result, string code, string message) =>
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
        });

    // --- Kreiranje i redosled ---

    [Test]
    public async Task HandleAsync_CreatesFolderInOfferingRoot()
    {
        var result = await _handler.HandleAsync(Command("  Vežbe "));

        Assert.That(result.IsSuccess, Is.True);
        var saved = (await RootFoldersAsync(OfferingId)).Single();
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.SameAs(result.Value));
            Assert.That(saved.Id, Is.Not.EqualTo(Guid.Empty));
            Assert.That(saved.CourseOfferingId, Is.EqualTo(OfferingId));
            Assert.That(saved.ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
            Assert.That(saved.Name, Is.EqualTo("Vežbe"));
            Assert.That(saved.SortOrder, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_PlacesNextFolderAtTheEnd()
    {
        // Mesto 5 (a ne 0) pokazuje da se gleda najveći redosled, a ne broj fascikli.
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 5));

        var result = await _handler.HandleAsync(Command("Vežbe"));

        Assert.That(result.Value.SortOrder, Is.EqualTo(6));
    }

    [Test]
    public async Task HandleAsync_IgnoresSubfoldersWhenChoosingNameAndOrder()
    {
        var parent = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        await _repository.AddAsync(parent);
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, parent.Id, "Vežbe", 3));

        var result = await _handler.HandleAsync(Command("Vežbe"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.SortOrder, Is.EqualTo(1));
    }

    // Istovremeni zahtev uklanja nadređenu fasciklu posle provere da postoji, a pre upisa podfascikle.
    [Test]
    public async Task HandleAsync_ParentRemovedBeforeSaving_ReturnsNotFoundAndSavesNothing()
    {
        var parent = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        await _repository.AddAsync(parent);
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.GetByIdAsync(parent.Id, It.IsAny<CancellationToken>()))
            .Returns(() => _repository.GetByIdAsync(parent.Id));
        repository
            .Setup(x => x.ListByParentAsync(OfferingId, parent.Id, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                Assert.That((await _repository.RemoveAsync(parent.Id)).IsSuccess, Is.True);
                return await _repository.ListByParentAsync(OfferingId, parent.Id);
            });
        repository
            .Setup(x => x.AddAsync(It.IsAny<MaterialFolder>(), It.IsAny<CancellationToken>()))
            .Returns((MaterialFolder folder, CancellationToken token) => _repository.AddAsync(folder, token));
        var handler = new CreateMaterialFolderHandler(
            repository.Object, new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        var result = await handler.HandleAsync(Command("Vežba 1", parentFolderId: parent.Id));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_WithParentFolder_CreatesFolderInsideIt()
    {
        var parent = (await _handler.HandleAsync(Command("Vežbe"))).Value;

        var result = await _handler.HandleAsync(Command("Vežba 1", parentFolderId: parent.Id));

        Assert.That(result.IsSuccess, Is.True);
        var saved = (await _repository.ListByParentAsync(OfferingId, parent.Id)).Value.Single();
        var root = await RootFoldersAsync(OfferingId);
        Assert.Multiple(() =>
        {
            Assert.That(saved, Is.SameAs(result.Value));
            Assert.That(saved.ParentFolderId, Is.EqualTo(parent.Id));
            Assert.That(saved.Name, Is.EqualTo("Vežba 1"));
            Assert.That(root.Single(), Is.SameAs(parent));
        });
    }

    [Test]
    public async Task HandleAsync_AllowsMoreThanTwoLevels()
    {
        var first = (await _handler.HandleAsync(Command("Vežbe"))).Value;
        var second = (await _handler.HandleAsync(Command("Vežba 1", parentFolderId: first.Id))).Value;

        var third = await _handler.HandleAsync(Command("Rešenja", parentFolderId: second.Id));

        Assert.That(third.IsSuccess, Is.True);
        Assert.That(third.Value.ParentFolderId, Is.EqualTo(second.Id));
    }

    [Test]
    public async Task HandleAsync_PlacesNextSubfolderAtTheEndOfItsLevel()
    {
        var parentId = Guid.NewGuid();
        await _repository.AddAsync(new MaterialFolder(parentId, OfferingId, MaterialFolder.RootId, "Vežbe", 0));
        // Veći redosled u korenu ne sme da utiče na redosled u nadređenoj fascikli.
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 9));

        var first = await _handler.HandleAsync(Command("Vežba 1", parentFolderId: parentId));
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, parentId, "Vežba 2", 5));
        var last = await _handler.HandleAsync(Command("Vežba 3", parentFolderId: parentId));

        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(first.Value.SortOrder, Is.Zero);
            Assert.That(last.IsSuccess, Is.True);
            Assert.That(last.Value.SortOrder, Is.EqualTo(6));
        });
    }

    [Test]
    public async Task HandleAsync_SubfolderNameMustBeFreeOnlyInItsParent()
    {
        var exercises = (await _handler.HandleAsync(Command("Vežbe"))).Value;
        var lectures = (await _handler.HandleAsync(Command("Predavanja"))).Value;
        await _handler.HandleAsync(Command("Prva nedelja", parentFolderId: exercises.Id));

        var sameParent = await _handler.HandleAsync(Command(" prva nedelja ", parentFolderId: exercises.Id));
        var otherParent = await _handler.HandleAsync(Command("Prva nedelja", parentFolderId: lectures.Id));

        AssertFailure(sameParent, "fascikla.naziv_zauzet", "Fascikla sa tim nazivom već postoji na ovom nivou.");
        Assert.That(otherParent.IsSuccess, Is.True);
        Assert.That((await _repository.ListByParentAsync(OfferingId, exercises.Id)).Value, Has.Count.EqualTo(1));
    }

    // --- Nadređena fascikla (US-02) ---

    // Koren uvek postoji, pa se ne traži u skladištu kao nadređena fascikla.
    [Test]
    public async Task HandleAsync_RootIdAsParent_CreatesFolderInRoot()
    {
        var result = await _handler.HandleAsync(Command("Vežbe", parentFolderId: MaterialFolder.RootId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await RootFoldersAsync(OfferingId)).Select(f => f.Id), Is.EqualTo(new[] { result.Value.Id }));
    }

    [Test]
    public async Task HandleAsync_RejectsUnknownParentAndSavesNothing()
    {
        await _handler.HandleAsync(Command("Vežbe"));

        var result = await _handler.HandleAsync(Command("Vežba 1", parentFolderId: Guid.NewGuid()));

        AssertFailure(result, "fascikla.nije_pronadjena", "Nadređena fascikla ne postoji.");
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Has.Count.EqualTo(1));
    }

    // Nastavnik je osoblje oba izvođenja, pa se odbija zbog fascikle, a ne zbog prava pristupa.
    [Test]
    public async Task HandleAsync_RejectsParentFromAnotherOfferingAndSavesNothing()
    {
        var foreignParent = (await _handler.HandleAsync(Command("Vežbe", offeringId: SecondOfferingId))).Value;

        var result = await _handler.HandleAsync(Command("Vežba 1", parentFolderId: foreignParent.Id));

        AssertFailure(result, "fascikla.nije_pronadjena", "Nadređena fascikla ne postoji.");
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Is.Empty);
        Assert.That((await _repository.ListByOfferingAsync(SecondOfferingId)).Value.Single(), Is.SameAs(foreignParent));
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeParentFolder()
    {
        var result = await _handler.HandleAsync(
            Command("Vežba 1", userId: Guid.NewGuid(), parentFolderId: Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
    }

    [Test]
    public async Task HandleAsync_PassesParentLookupFailureUpwardAndSavesNothing()
    {
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", new MaterialFolder()));
        var handler = new CreateMaterialFolderHandler(repository.Object, Staff());

        var result = await handler.HandleAsync(Command("Vežba 1", parentFolderId: Guid.NewGuid()));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        repository.Verify(x => x.AddAsync(
            It.IsAny<MaterialFolder>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Granični slučaj: najkraći dozvoljen naziv.
    [Test]
    public async Task HandleAsync_AcceptsSingleCharacterName()
    {
        var result = await _handler.HandleAsync(Command("A"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Name, Is.EqualTo("A"));
    }

    // --- Naziv ---

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\t\n")]
    [TestCase(null)]
    public async Task HandleAsync_RejectsBlankNameAndSavesNothing(string? name)
    {
        var result = await _handler.HandleAsync(Command(name!));

        AssertFailure(result, "fascikla.validacija", "Naziv fascikle je obavezan.");
        Assert.That(await RootFoldersAsync(OfferingId), Is.Empty);
    }

    [TestCase("Vežbe")]
    [TestCase(" vežbe ")]
    public async Task HandleAsync_RejectsNameAlreadyUsedInRoot(string name)
    {
        await _handler.HandleAsync(Command("Vežbe"));

        var result = await _handler.HandleAsync(Command(name));

        AssertFailure(result, "fascikla.naziv_zauzet", "Fascikla sa tim nazivom već postoji na ovom nivou.");
        Assert.That(await RootFoldersAsync(OfferingId), Has.Count.EqualTo(1));
    }

    [Test]
    public async Task HandleAsync_AllowsSameNameOnAnotherOffering()
    {
        await _handler.HandleAsync(Command("Vežbe"));

        var result = await _handler.HandleAsync(Command("Vežbe", offeringId: SecondOfferingId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.SortOrder, Is.Zero);
    }

    // --- Pravo pristupa (ST-005) ---

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndSavesNothing()
    {
        var result = await _handler.HandleAsync(Command("Vežbe", userId: Guid.NewGuid()));

        AssertFailure(result, "fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može kreirati fasciklu.");
        Assert.That(await RootFoldersAsync(OfferingId), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOfferingAndSavesNothing()
    {
        var otherOffering = Guid.NewGuid();

        var result = await _handler.HandleAsync(Command("Vežbe", offeringId: otherOffering));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(await RootFoldersAsync(otherOffering), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserOrOfferingWithoutAskingStaffChecker()
    {
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new CreateMaterialFolderHandler(_repository, checker.Object);

        var withoutUser = await handler.HandleAsync(Command("Vežbe", userId: Guid.Empty));
        var withoutOffering = await handler.HandleAsync(Command("Vežbe", offeringId: Guid.Empty));

        Assert.That(withoutUser.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(withoutOffering.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeValidatingName()
    {
        var result = await _handler.HandleAsync(Command("   ", userId: Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
    }

    // --- Otkazivanje i greške repozitorijuma ---

    [Test]
    public async Task HandleAsync_CanceledRequestSavesNothing()
    {
        var result = await _handler.HandleAsync(Command("Vežbe"), new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(await RootFoldersAsync(OfferingId), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_PassesAddFailureUpward()
    {
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.ListByParentAsync(OfferingId, MaterialFolder.RootId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Success([]));
        repository
            .Setup(x => x.AddAsync(It.IsAny<MaterialFolder>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("fascikla.redosled_zauzet", "Zauzeto.", new Unit()));
        var handler = new CreateMaterialFolderHandler(repository.Object, Staff());

        var result = await handler.HandleAsync(Command("Vežbe"));

        AssertFailure(result, "fascikla.redosled_zauzet", "Zauzeto.");
    }

    [Test]
    public async Task HandleAsync_PassesListFailureUpwardAndSavesNothing()
    {
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.ListByParentAsync(OfferingId, MaterialFolder.RootId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", []));
        var handler = new CreateMaterialFolderHandler(repository.Object, Staff());

        var result = await handler.HandleAsync(Command("Vežbe"));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        repository.Verify(x => x.AddAsync(
            It.IsAny<MaterialFolder>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
