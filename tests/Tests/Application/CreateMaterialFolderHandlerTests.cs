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

    private static CreateMaterialFolderCommand Command(string name, Guid? userId = null, Guid? offeringId = null) =>
        new(userId ?? TeacherId, offeringId ?? OfferingId, name);

    private async Task<IReadOnlyList<MaterialFolder>> RootFoldersAsync(Guid offeringId) =>
        (await _repository.ListByParentAsync(offeringId, null)).Value;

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
            Assert.That(saved.ParentFolderId, Is.Null);
            Assert.That(saved.Name, Is.EqualTo("Vežbe"));
            Assert.That(saved.SortOrder, Is.Zero);
        });
    }

    [Test]
    public async Task HandleAsync_PlacesNextFolderAtTheEnd()
    {
        // Mesto 5 (a ne 0) pokazuje da se gleda najveći redosled, a ne broj fascikli.
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, null, "Predavanja", 5));

        var result = await _handler.HandleAsync(Command("Vežbe"));

        Assert.That(result.Value.SortOrder, Is.EqualTo(6));
    }

    [Test]
    public async Task HandleAsync_IgnoresSubfoldersWhenChoosingNameAndOrder()
    {
        await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, Guid.NewGuid(), "Vežbe", 3));

        var result = await _handler.HandleAsync(Command("Vežbe"));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.SortOrder, Is.Zero);
    }

    [Test]
    public async Task HandleAsync_WithParentFolder_CreatesFolderInsideIt()
    {
        var parent = (await _handler.HandleAsync(Command("Vežbe"))).Value;

        var result = await _handler.HandleAsync(Command("Vežba 1") with { ParentFolderId = parent.Id });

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
            .Setup(x => x.ListByParentAsync(OfferingId, null, It.IsAny<CancellationToken>()))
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
            .Setup(x => x.ListByParentAsync(OfferingId, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<MaterialFolder>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", []));
        var handler = new CreateMaterialFolderHandler(repository.Object, Staff());

        var result = await handler.HandleAsync(Command("Vežbe"));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        repository.Verify(x => x.AddAsync(
            It.IsAny<MaterialFolder>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
