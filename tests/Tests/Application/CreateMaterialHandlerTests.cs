using Moq;
using NUnit.Framework;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;

namespace Tests.Application;

// Refaktor bez izuzetaka (ADR-0005): umesto Assert.ThrowsAsync proverava se IsFailure i kod greške.
// Provere "ništa nije sačuvano" (Times.Never) su ostale, jer su one suština ovih testova.
[TestFixture]
public sealed class CreateMaterialHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialStore _store = null!;
    private InMemoryMaterialFolderRepository _folders = null!;

    [SetUp]
    public void SetUp()
    {
        _store = new InMemoryMaterialStore();
        _folders = new InMemoryMaterialFolderRepository(_store);
    }

    private static InMemoryOfferingStaffChecker StaffOnOffering() =>
        new([(TeacherId, OfferingId)]);

    // Moq bez Setup-a za AddAsync vraća null umesto MaterialResult, pa handler ne bi mogao
    // da proveri IsFailure. Zato mock repozitorijuma uvek dobija uspešan upis.
    private static Mock<IMaterialRepository> RepositoryMock()
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.AddAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Success(new Unit()));
        return repository;
    }

    // --- Kreiranje i validacija (tačka 2) ---

    [Test]
    public async Task HandleAsync_CreatesDraftMaterialOnOffering()
    {
        var repository = RepositoryMock();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, " Predavanje 1 ", "Uvod"));

        Assert.That(result.IsSuccess, Is.True);
        var id = result.Value;
        Assert.That(id, Is.Not.EqualTo(Guid.Empty));
        repository.Verify(x => x.AddAsync(
            It.Is<Material>(m =>
                m.Id == id &&
                m.CourseOfferingId == OfferingId &&
                m.Name == "Predavanje 1" &&
                m.Description == "Uvod" &&
                m.PublicationState == MaterialPublicationState.Draft),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_AllowsMissingDescription()
    {
        var repository = new InMemoryMaterialRepository();
        var handler = new CreateMaterialHandler(repository, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Predavanje 1", string.Empty));

        Assert.That(result.IsSuccess, Is.True);
        var saved = await repository.GetByIdAsync(result.Value);
        Assert.That(saved.IsSuccess, Is.True);
        Assert.That(saved.Value.Description, Is.Empty);
    }

    // Granični slučaj: najkraći dozvoljen naziv.
    [Test]
    public async Task HandleAsync_AcceptsSingleCharacterName()
    {
        var repository = new InMemoryMaterialRepository();
        var handler = new CreateMaterialHandler(repository, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(new CreateMaterialCommand(TeacherId, OfferingId, "A", string.Empty));

        Assert.That(result.IsSuccess, Is.True);
        var saved = (await repository.GetByIdAsync(result.Value)).Value;
        Assert.That(saved.Name, Is.EqualTo("A"));
    }

    // Ranije Material_Constructor_RejectsBlankName: pravilo je prešlo iz Material u handler.
    [TestCase("")]
    [TestCase("   ")]
    public async Task HandleAsync_RejectsBlankNameAndSavesNothing(string name)
    {
        var repository = RepositoryMock();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, name, "Opis"));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.validacija"));
        Assert.That(result.Error.Message, Is.EqualTo("Naziv materijala je obavezan."));
        Assert.That(result.Value, Is.EqualTo(Guid.Empty));
        repository.Verify(x => x.AddAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_CreatesDistinctMaterialsForSameName()
    {
        var repository = new InMemoryMaterialRepository();
        var handler = new CreateMaterialHandler(repository, _folders, StaffOnOffering());

        var first = await handler.HandleAsync(new CreateMaterialCommand(TeacherId, OfferingId, "Vezbe", string.Empty));
        var second = await handler.HandleAsync(new CreateMaterialCommand(TeacherId, OfferingId, "Vezbe", string.Empty));

        Assert.That(first.IsSuccess, Is.True);
        Assert.That(second.IsSuccess, Is.True);
        Assert.That(first.Value, Is.Not.EqualTo(second.Value));
    }

    // Greška nižeg sloja (repozitorijuma) se ne gubi, nego stiže do pozivaoca sa istim kodom.
    [Test]
    public async Task HandleAsync_PassesRepositoryFailureUpward()
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.AddAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("materijal.duplikat", "Materijal već postoji.", new Unit()));
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Predavanje 1", string.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.duplikat"));
        Assert.That(result.Error.Message, Is.EqualTo("Materijal već postoji."));
        Assert.That(result.Value, Is.EqualTo(Guid.Empty));
    }

    // Otkazan zahtev: korisnik dobija zahtev.otkazan (ne pogrešno "pristup odbijen"),
    // provera osoblja se ne poziva i ništa se ne upisuje (i bez izuzetka).
    [Test]
    public async Task HandleAsync_CanceledRequestSavesNothing()
    {
        var repository = RepositoryMock();
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new CreateMaterialHandler(repository.Object, _folders, checker.Object);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Predavanje 1", string.Empty), cts.Token);

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(result.Error.Message, Is.EqualTo("Zahtev je otkazan."));
        Assert.That(result.Value, Is.EqualTo(Guid.Empty));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(x => x.AddAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Provera nastavnog osoblja izvođenja, ST-005 (tačka 3) ---

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndSavesNothing()
    {
        var repository = RepositoryMock();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(Guid.NewGuid(), OfferingId, "Predavanje 1", string.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        Assert.That(result.Error.Message, Is.EqualTo("Samo nastavno osoblje izvođenja može kreirati materijal."));
        repository.Verify(x => x.AddAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOfferingAndSavesNothing()
    {
        var repository = RepositoryMock();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());
        var otherOffering = Guid.NewGuid();

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, otherOffering, "Predavanje 1", string.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        repository.Verify(x => x.AddAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserWithoutAskingStaffChecker()
    {
        var repository = RepositoryMock();
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new CreateMaterialHandler(repository.Object, _folders, checker.Object);

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(Guid.Empty, OfferingId, "Predavanje 1", string.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        repository.Verify(x => x.AddAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    // Ranije Material_Constructor_RejectsEmptyCourseOffering: prazno izvođenje se odbija
    // već na proveri pristupa, pre validacije.
    [Test]
    public async Task HandleAsync_RejectsEmptyOfferingAndSavesNothing()
    {
        var repository = RepositoryMock();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, Guid.Empty, "Predavanje 1", string.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        repository.Verify(x => x.AddAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeValidatingName()
    {
        var repository = RepositoryMock();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        // Korisnik van osoblja dobija odbijanje pristupa, ne grešku validacije.
        var result = await handler.HandleAsync(
            new CreateMaterialCommand(Guid.NewGuid(), OfferingId, "   ", string.Empty));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
    }

    [Test]
    public async Task HandleAsync_AsksStaffCheckerForRequestingUserAndOffering()
    {
        var repository = RepositoryMock();
        var checker = new Mock<IOfferingStaffChecker>();
        checker.Setup(x => x.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var handler = new CreateMaterialHandler(repository.Object, _folders, checker.Object);

        var result = await handler.HandleAsync(new CreateMaterialCommand(TeacherId, OfferingId, "Predavanje 1", string.Empty));

        Assert.That(result.IsSuccess, Is.True);
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            TeacherId, OfferingId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // --- Fascikla materijala (ST-010, US-05) ---

    private async Task<Guid> AddFolderAsync(Guid offeringId, Guid parentId = default)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId, parentId, "Vežbe", 0);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder.Id;
    }

    [Test]
    public async Task HandleAsync_WithoutFolder_CreatesMaterialInRootWithoutReadingFolders()
    {
        var repository = new InMemoryMaterialRepository();
        var folders = new Mock<IMaterialFolderRepository>(MockBehavior.Strict);
        var handler = new CreateMaterialHandler(repository, folders.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new CreateMaterialCommand(TeacherId, OfferingId, "Zadaci", string.Empty));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await repository.GetByIdAsync(result.Value)).Value.FolderId, Is.EqualTo(MaterialFolder.RootId));
        folders.VerifyNoOtherCalls();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task HandleAsync_FolderOfSameOffering_CreatesMaterialInIt(bool isSubfolder)
    {
        var repository = new InMemoryMaterialRepository(_store);
        var folderId = await AddFolderAsync(OfferingId);
        if (isSubfolder)
            folderId = await AddFolderAsync(OfferingId, folderId);
        var handler = new CreateMaterialHandler(repository, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Zadaci", string.Empty, folderId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await repository.GetByIdAsync(result.Value)).Value.FolderId, Is.EqualTo(folderId));
    }

    // Isti kod i poruka u oba slučaja: odgovor ne otkriva da fascikla postoji na drugom izvođenju.
    [TestCase(false)]
    [TestCase(true)]
    public async Task HandleAsync_UnknownFolderOrFolderOfOtherOffering_IsRejectedTheSameWay(bool existsOnOtherOffering)
    {
        var repository = RepositoryMock();
        var folderId = existsOnOtherOffering ? await AddFolderAsync(Guid.NewGuid()) : Guid.NewGuid();
        var handler = new CreateMaterialHandler(repository.Object, _folders, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Zadaci", string.Empty, folderId));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
            Assert.That(result.Error.Message, Is.EqualTo("Izabrana fascikla ne postoji."));
            Assert.That(result.Value, Is.EqualTo(Guid.Empty));
        });
        repository.Verify(x => x.AddAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Izričito izabran koren je isto što i izostavljena fascikla: koren se ne traži u skladištu.
    [Test]
    public async Task HandleAsync_RootId_CreatesMaterialInRootWithoutReadingFolders()
    {
        var repository = new InMemoryMaterialRepository();
        var folders = new Mock<IMaterialFolderRepository>(MockBehavior.Strict);
        var handler = new CreateMaterialHandler(repository, folders.Object, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Zadaci", string.Empty, MaterialFolder.RootId));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await repository.GetByIdAsync(result.Value)).Value.FolderId, Is.EqualTo(MaterialFolder.RootId));
        folders.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedWithoutReadingFolder()
    {
        var repository = RepositoryMock();
        var folders = new Mock<IMaterialFolderRepository>(MockBehavior.Strict);
        var handler = new CreateMaterialHandler(repository.Object, folders.Object, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(Guid.NewGuid(), OfferingId, "Zadaci", string.Empty, Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        folders.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_ReadingFolderFails_PassesItsErrorAndSavesNothing()
    {
        var repository = RepositoryMock();
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", new MaterialFolder()));
        var handler = new CreateMaterialHandler(repository.Object, folders.Object, StaffOnOffering());

        var result = await handler.HandleAsync(
            new CreateMaterialCommand(TeacherId, OfferingId, "Zadaci", string.Empty, Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        repository.Verify(x => x.AddAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Constructor_RejectsMissingStaffChecker je obrisan zajedno sa ThrowIfNull čuvarima (ADR-0005).
}
