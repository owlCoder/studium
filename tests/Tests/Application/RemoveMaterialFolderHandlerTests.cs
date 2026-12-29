using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Uklanjanje fascikle (ST-010, US-10): samo prazna fascikla, pravo pristupa (ST-005) i greške
/// kao MaterialResult (ADR-0005). Odbijen zahtev ništa ne menja.
/// </summary>
[TestFixture]
public sealed class RemoveMaterialFolderHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _repository = null!;
    private RemoveMaterialFolderHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _materials = new InMemoryMaterialRepository();
        _repository = new InMemoryMaterialFolderRepository();
        _handler = new RemoveMaterialFolderHandler(_materials, _repository, Staff());
    }

    private static InMemoryOfferingStaffChecker Staff() => new([(TeacherId, OfferingId)]);

    private async Task<MaterialFolder> AddAsync(
        string name, int sortOrder = 0, Guid parentId = default, Guid? offeringId = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);
        Assert.That((await _repository.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private async Task<Material> AddMaterialAsync(
        Guid folderId, MaterialPublicationState state = MaterialPublicationState.Draft)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Skripta", "", folderId);
        if (state != MaterialPublicationState.Draft)
            material.Publish();
        if (state == MaterialPublicationState.Withdrawn)
            material.Withdraw();
        Assert.That(material.PublicationState, Is.EqualTo(state));
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private async Task<bool> ExistsAsync(MaterialFolder folder) =>
        (await _repository.GetByIdAsync(folder.Id)).IsSuccess;

    private static RemoveMaterialFolderCommand Command(MaterialFolder folder, Guid? userId = null) =>
        new(userId ?? TeacherId, folder.Id);

    private static void AssertFailure(MaterialResult<Unit> result, string code, string message) =>
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
        });

    // --- Uklanjanje ---

    [Test]
    public async Task HandleAsync_RemovesEmptyRootFolderAndKeepsOthers()
    {
        var first = await AddAsync("Predavanja", 0);
        var removed = await AddAsync("Vežbe", 1);
        var last = await AddAsync("Ispiti", 2);

        var result = await _handler.HandleAsync(Command(removed));

        Assert.That(result.IsSuccess, Is.True);
        var remaining = (await _repository.ListByOfferingAsync(OfferingId)).Value;
        Assert.That(remaining, Is.EquivalentTo(new[] { first, last }));
    }

    [Test]
    public async Task HandleAsync_RemovesEmptySubfolderAndKeepsParent()
    {
        var parent = await AddAsync("Vežbe");
        var child = await AddAsync("Vežba 1", parentId: parent.Id);

        var result = await _handler.HandleAsync(Command(child));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await ExistsAsync(child), Is.False);
        Assert.That(await ExistsAsync(parent), Is.True);
    }

    // --- Neprazna fascikla ---

    [TestCase(MaterialPublicationState.Draft)]
    [TestCase(MaterialPublicationState.Published)]
    [TestCase(MaterialPublicationState.Withdrawn)]
    public async Task HandleAsync_FolderWithMaterialInAnyState_IsRejectedAndChangesNothing(MaterialPublicationState state)
    {
        var folder = await AddAsync("Vežbe");
        var material = await AddMaterialAsync(folder.Id, state);

        var result = await _handler.HandleAsync(Command(folder));

        AssertFailure(result, "fascikla.nije_prazna", "Fascikla nije prazna. Prvo premestite materijale i uklonite podfascikle.");
        Assert.That(await ExistsAsync(folder), Is.True);
        Assert.That((await _materials.GetByIdAsync(material.Id)).Value.FolderId, Is.EqualTo(folder.Id));
    }

    // I prazna podfascikla je sadržaj. Ugnežđene fascikle se zato uklanjaju odozdo naviše.
    [Test]
    public async Task HandleAsync_FolderWithSubfolder_IsRejectedUntilSubfolderIsRemoved()
    {
        var parent = await AddAsync("Vežbe");
        var child = await AddAsync("Vežba 1", parentId: parent.Id);

        var rejected = await _handler.HandleAsync(Command(parent));

        AssertFailure(rejected, "fascikla.nije_prazna", "Fascikla nije prazna. Prvo premestite materijale i uklonite podfascikle.");
        Assert.That(await ExistsAsync(parent), Is.True);
        Assert.That(await ExistsAsync(child), Is.True);

        Assert.That((await _handler.HandleAsync(Command(child))).IsSuccess, Is.True);
        Assert.That((await _handler.HandleAsync(Command(parent))).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_MaterialsOutsideFolder_DoNotPreventRemoval()
    {
        var removed = await AddAsync("Vežbe", 0);
        var other = await AddAsync("Predavanja", 1);
        await AddMaterialAsync(folderId: MaterialFolder.RootId);
        await AddMaterialAsync(other.Id);

        var result = await _handler.HandleAsync(Command(removed));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await ExistsAsync(removed), Is.False);
    }

    [Test]
    public async Task HandleAsync_AfterMaterialIsMoved_RemovesFolderAndKeepsMaterial()
    {
        var folder = await AddAsync("Vežbe", 0);
        var target = await AddAsync("Predavanja", 1);
        var material = await AddMaterialAsync(folder.Id);
        var moved = await new MoveMaterialToFolderHandler(_materials, _repository, Staff())
            .HandleAsync(new MoveMaterialToFolderCommand(TeacherId, material.Id, target.Id));
        Assert.That(moved.IsSuccess, Is.True);

        var result = await _handler.HandleAsync(Command(folder));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await ExistsAsync(folder), Is.False);
        Assert.That((await _materials.GetByIdAsync(material.Id)).Value.FolderId, Is.EqualTo(target.Id));
    }

    // Neovlašćen korisnik ne sme iz odgovora da sazna da li fascikla ima sadržaj.
    [Test]
    public async Task HandleAsync_NonStaffOnNonEmptyFolder_GetsAccessDeniedWithoutReadingMaterials()
    {
        var folder = await AddAsync("Vežbe");
        await AddAsync("Vežba 1", parentId: folder.Id);
        var materials = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var handler = new RemoveMaterialFolderHandler(materials.Object, _repository, Staff());

        var result = await handler.HandleAsync(Command(folder, userId: Guid.NewGuid()));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    // --- Postojanje fascikle i pravo pristupa (ST-005) ---

    [Test]
    public async Task HandleAsync_UnknownFolder_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(new RemoveMaterialFolderCommand(TeacherId, Guid.NewGuid()));

        AssertFailure(result, "fascikla.nije_pronadjena", "Fascikla ne postoji.");
    }

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndChangesNothing()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder, userId: Guid.NewGuid()));

        AssertFailure(result, "fascikla.pristup_odbijen", "Samo nastavno osoblje izvođenja može ukloniti fasciklu.");
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    // Pravo se proverava nad izvođenjem fascikle, pa osoblje drugog izvođenja ne može da ukloni tuđu fasciklu.
    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOffering()
    {
        var folder = await AddAsync("Vežbe", offeringId: OtherOfferingId);

        var result = await _handler.HandleAsync(Command(folder));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserWithoutAskingStaffChecker()
    {
        var folder = await AddAsync("Vežbe");
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = new RemoveMaterialFolderHandler(_materials, _repository, checker.Object);

        var result = await handler.HandleAsync(Command(folder, userId: Guid.Empty));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(await ExistsAsync(folder), Is.True);
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // --- Otkazivanje i greške repozitorijuma ---

    [Test]
    public async Task HandleAsync_CanceledRequestChangesNothing()
    {
        var folder = await AddAsync("Vežbe");

        var result = await _handler.HandleAsync(Command(folder), new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    [Test]
    public async Task HandleAsync_PassesLookupFailureUpwardWithoutRemoving()
    {
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new MaterialFolder()));
        var handler = new RemoveMaterialFolderHandler(_materials, repository.Object, Staff());

        var result = await handler.HandleAsync(new RemoveMaterialFolderCommand(TeacherId, Guid.NewGuid()));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        repository.Verify(x => x.RemoveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // Ako se materijali ne mogu pročitati, ne zna se da li je fascikla prazna, pa se ne uklanja.
    [Test]
    public async Task HandleAsync_PassesMaterialListFailureUpwardWithoutRemoving()
    {
        var folder = await AddAsync("Vežbe");
        var materials = new Mock<IMaterialRepository>();
        materials
            .Setup(x => x.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<Material>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", Array.Empty<Material>()));
        var handler = new RemoveMaterialFolderHandler(materials.Object, _repository, Staff());

        var result = await handler.HandleAsync(Command(folder));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(await ExistsAsync(folder), Is.True);
    }

    // Istovremeni zahtev je uklonio fasciklu posle čitanja: greška uklanjanja se ne prijavljuje kao uspeh.
    [Test]
    public async Task HandleAsync_PassesRemoveFailureUpward()
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        var repository = new Mock<IMaterialFolderRepository>();
        repository
            .Setup(x => x.GetByIdAsync(folder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialFolder>.Success(folder));
        repository
            .Setup(x => x.RemoveAsync(folder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("fascikla.nije_pronadjena", "Fascikla ne postoji.", new Unit()));
        var handler = new RemoveMaterialFolderHandler(_materials, repository.Object, Staff());

        var result = await handler.HandleAsync(Command(folder));

        AssertFailure(result, "fascikla.nije_pronadjena", "Fascikla ne postoji.");
    }
}
