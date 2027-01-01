using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-010, US-04: stablo fascikli i materijala jednog izvođenja za nastavnika.
/// Fascikle se čitaju iz pravog memorijskog skladišta; zamena se koristi samo za greške i
/// podatke koje to skladište ne dozvoljava.
/// </summary>
[TestFixture]
public sealed class GetMaterialStructureForStaffHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;

    [SetUp]
    public void SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
    }

    private static MaterialFolder Folder(string name, int order = 1, Guid parentId = default) =>
        new(Guid.NewGuid(), OfferingId, parentId, name, order);

    private async Task<Material> AddMaterialAsync(string name, Guid folderId = default)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, name, "", folderId);
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private static IMaterialFolderRepository FoldersReturning(MaterialResult<IReadOnlyList<MaterialFolder>> result)
    {
        var folders = new Mock<IMaterialFolderRepository>();
        folders
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return folders.Object;
    }

    private static Task<MaterialResult<MaterialFolderNode>> HandleAsync(
        IMaterialRepository materials,
        IMaterialFolderRepository folders) =>
        new GetMaterialStructureForStaffHandler(
            materials,
            folders,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]))
            .HandleAsync(new GetMaterialStructureForStaffQuery(TeacherId, OfferingId));

    private async Task<MaterialResult<MaterialFolderNode>> HandleAsync(params MaterialFolder[] folders)
    {
        foreach (var folder in folders)
            Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);

        return await HandleAsync(_materials, _folders);
    }

    private static void AssertFailure(MaterialResult<MaterialFolderNode> result, string code)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Value.IsEmpty, Is.True);
        });
    }

    // --- Pozitivno ponašanje ---

    [Test]
    public async Task HandleAsync_NestedFolders_ReturnsTreeWithMaterialsAndState()
    {
        var exercises = Folder("Vežbe");
        var first = Folder("Vežba 1", parentId: exercises.Id);
        var plan = await AddMaterialAsync("Plan rada");
        var tasks = await AddMaterialAsync("Zadaci");
        tasks.Publish();
        await _materials.UpdateAsync(tasks);

        var result = await HandleAsync(exercises, first);

        Assert.That(result.IsSuccess, Is.True);
        var exercisesNode = result.Value.Folders.Single();
        var firstNode = exercisesNode.Folders.Single();
        Assert.Multiple(() =>
        {
            Assert.That(exercisesNode.Name, Is.EqualTo("Vežbe"));
            Assert.That(exercisesNode.Materials, Is.Empty);
            Assert.That(firstNode.Name, Is.EqualTo("Vežba 1"));
            Assert.That(firstNode.IsEmpty, Is.True);
            Assert.That(result.Value.Materials.Select(m => (m.Id, m.Name, m.PublicationState)), Is.EqualTo(new[]
            {
                (plan.Id, "Plan rada", MaterialPublicationState.Draft),
                (tasks.Id, "Zadaci", MaterialPublicationState.Published)
            }));
        });
    }

    // US-09: materijali idu redom kojim su dodati, a ne po nazivu.
    [Test]
    public async Task HandleAsync_FoldersAndMaterialsByOrder()
    {
        await AddMaterialAsync("vežbe");
        await AddMaterialAsync("Animacije");

        var result = await HandleAsync(Folder("A", order: 2), Folder("B", order: 1));

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Folders.Select(f => f.Name), Is.EqualTo(new[] { "B", "A" }));
            Assert.That(result.Value.Materials.Select(m => m.Name), Is.EqualTo(new[] { "vežbe", "Animacije" }));
        });
    }

    // US-05: materijal je samo u svojoj fascikli, na bilo kom nivou, a bez fascikle je u korenu.
    [Test]
    public async Task HandleAsync_MaterialsInFolders_AreShownOnlyInTheirFolder()
    {
        var exercises = Folder("Vežbe");
        var first = Folder("Vežba 1", parentId: exercises.Id);
        await _folders.AddAsync(exercises);
        await _folders.AddAsync(first);
        await AddMaterialAsync("Plan rada");
        await AddMaterialAsync("Uputstvo", exercises.Id);
        await AddMaterialAsync("Zadaci", first.Id);
        await AddMaterialAsync("Primeri", first.Id);

        var result = await HandleAsync();

        Assert.That(result.IsSuccess, Is.True);
        var exercisesNode = result.Value.Folders.Single();
        var firstNode = exercisesNode.Folders.Single();
        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Materials.Select(m => m.Name), Is.EqualTo(new[] { "Plan rada" }));
            Assert.That(exercisesNode.Materials.Select(m => m.Name), Is.EqualTo(new[] { "Uputstvo" }));
            Assert.That(firstNode.Materials.Select(m => m.Name), Is.EqualTo(new[] { "Zadaci", "Primeri" }));
        });
    }

    [Test]
    public async Task HandleAsync_FolderOfOtherOffering_IsNotShown()
    {
        var result = await HandleAsync(
            Folder("Vežbe"),
            new MaterialFolder(Guid.NewGuid(), Guid.NewGuid(), MaterialFolder.RootId, "Tuđa fascikla", 1));

        Assert.That(result.Value.Folders.Select(f => f.Name), Is.EqualTo(new[] { "Vežbe" }));
    }

    // --- Granično ponašanje ---

    [Test]
    public async Task HandleAsync_NoFoldersAndMaterials_ReturnsEmptyStructureAsSuccess()
    {
        var result = await HandleAsync();

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.IsEmpty, Is.True);
        });
    }

    // --- Negativno ponašanje ---

    // Skladište odbija nepostojeću nadređenu fasciklu, pa neispravne fascikle u ovim testovima daje mock.
    [Test]
    public async Task HandleAsync_FolderWithUnknownParent_ReturnsInvalidStructure()
    {
        var result = await HandleAsync(
            _materials,
            FoldersReturning(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                [Folder("Vežba 1", parentId: Guid.NewGuid())])));

        AssertFailure(result, "struktura.neispravna");
    }

    // Materijal se ne prebacuje prećutno u koren, da se greška u podacima ne bi sakrila.
    [Test]
    public async Task HandleAsync_MaterialInUnknownFolder_ReturnsInvalidStructure()
    {
        // Skladište ne prima materijal u nepostojećoj fascikli, pa neispravne podatke daje mock.
        var materials = new Mock<IMaterialRepository>();
        materials
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<Material>>.Success(
                [new Material(Guid.NewGuid(), OfferingId, "Zadaci", "", Guid.NewGuid())]));
        await _folders.AddAsync(Folder("Vežbe"));

        var result = await HandleAsync(materials.Object, _folders);

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_FoldersInCycle_ReturnsInvalidStructure()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var result = await HandleAsync(
            _materials,
            FoldersReturning(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
            [
                new MaterialFolder(first, OfferingId, second, "Vežbe", 1),
                new MaterialFolder(second, OfferingId, first, "Vežba 1", 1)
            ])));

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_RepeatedFolderId_ReturnsInvalidStructure()
    {
        var folder = Folder("Vežbe");

        var result = await HandleAsync(
            _materials,
            FoldersReturning(MaterialResult<IReadOnlyList<MaterialFolder>>.Success(
                [folder, new MaterialFolder(folder.Id, OfferingId, folder.Id, "Vežbe 2", 1)])));

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndNothingIsRead()
    {
        var materials = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var folders = new Mock<IMaterialFolderRepository>(MockBehavior.Strict);
        var handler = new GetMaterialStructureForStaffHandler(
            materials.Object,
            folders.Object,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        var result = await handler.HandleAsync(new GetMaterialStructureForStaffQuery(Guid.NewGuid(), OfferingId));

        AssertFailure(result, "fascikla.pristup_odbijen");
        materials.VerifyNoOtherCalls();
        folders.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledWithoutAskingStaff()
    {
        var staff = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);
        var handler = new GetMaterialStructureForStaffHandler(
            _materials,
            _folders,
            staff.Object);

        var result = await handler.HandleAsync(
            new GetMaterialStructureForStaffQuery(TeacherId, OfferingId),
            new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan");
        staff.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_ReadingFoldersFails_ReturnsItsError()
    {
        var result = await HandleAsync(
            _materials,
            FoldersReturning(MaterialResult<IReadOnlyList<MaterialFolder>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", [])));

        AssertFailure(result, "zahtev.otkazan");
    }

    [Test]
    public async Task HandleAsync_ReadingMaterialsFails_ReturnsItsError()
    {
        var materials = new Mock<IMaterialRepository>();
        materials
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<Material>>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", []));

        var result = await HandleAsync(materials.Object, _folders);

        AssertFailure(result, "zahtev.otkazan");
    }
}
