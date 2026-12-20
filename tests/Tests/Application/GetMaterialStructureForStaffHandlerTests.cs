using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-010, US-04: stablo fascikli i materijala jednog izvođenja za nastavnika.
/// </summary>
[TestFixture]
public sealed class GetMaterialStructureForStaffHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;

    [SetUp]
    public void SetUp() => _materials = new InMemoryMaterialRepository();

    private static MaterialFolder Folder(string name, int order = 1, Guid? parentId = null) =>
        new(Guid.NewGuid(), OfferingId, parentId, name, order);

    private async Task<Material> AddMaterialAsync(string name)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, name, "");
        await _materials.AddAsync(material);
        return material;
    }

    private static IMaterialStructureReader ReaderReturning(MaterialResult<MaterialStructureData> result)
    {
        var reader = new Mock<IMaterialStructureReader>();
        reader
            .Setup(r => r.GetByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(result);
        return reader.Object;
    }

    private Task<MaterialResult<MaterialFolderNode>> HandleAsync(
        IReadOnlyList<MaterialFolder> folders,
        params MaterialPlacement[] placements)
    {
        var handler = new GetMaterialStructureForStaffHandler(
            _materials,
            ReaderReturning(MaterialResult<MaterialStructureData>.Success(new MaterialStructureData(folders, placements))),
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        return handler.HandleAsync(new GetMaterialStructureForStaffQuery(TeacherId, OfferingId));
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
        var inRoot = await AddMaterialAsync("Plan rada");
        var inFolder = await AddMaterialAsync("Zadaci");
        inFolder.Publish();

        var result = await HandleAsync([first, exercises], new MaterialPlacement(inFolder.Id, first.Id));

        Assert.That(result.IsSuccess, Is.True);
        var exercisesNode = result.Value.Folders.Single();
        var firstNode = exercisesNode.Folders.Single();
        Assert.Multiple(() =>
        {
            Assert.That(exercisesNode.Name, Is.EqualTo("Vežbe"));
            Assert.That(exercisesNode.Materials, Is.Empty);
            Assert.That(firstNode.Name, Is.EqualTo("Vežba 1"));
            Assert.That(firstNode.Materials, Is.EqualTo(new[]
            {
                new StaffMaterialListItem(inFolder.Id, "Zadaci", MaterialPublicationState.Published)
            }));
            Assert.That(result.Value.Materials, Is.EqualTo(new[]
            {
                new StaffMaterialListItem(inRoot.Id, "Plan rada", MaterialPublicationState.Draft)
            }));
        });
    }

    [Test]
    public async Task HandleAsync_FoldersByOrderAndMaterialsByName()
    {
        await AddMaterialAsync("vežbe");
        await AddMaterialAsync("Animacije");

        var result = await HandleAsync([Folder("A", order: 2), Folder("B", order: 1)]);

        Assert.Multiple(() =>
        {
            Assert.That(result.Value.Folders.Select(f => f.Name), Is.EqualTo(new[] { "B", "A" }));
            Assert.That(result.Value.Materials.Select(m => m.Name), Is.EqualTo(new[] { "Animacije", "vežbe" }));
        });
    }

    // --- Granično ponašanje ---

    [Test]
    public async Task HandleAsync_NoFoldersAndMaterials_ReturnsEmptyStructureAsSuccess()
    {
        var result = await HandleAsync([]);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.IsEmpty, Is.True);
        });
    }

    // --- Negativno ponašanje ---

    [Test]
    public async Task HandleAsync_FolderWithUnknownParent_ReturnsInvalidStructure()
    {
        var result = await HandleAsync([Folder("Vežba 1", parentId: Guid.NewGuid())]);

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_FoldersInCycle_ReturnsInvalidStructure()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();

        var result = await HandleAsync(
        [
            new MaterialFolder(first, OfferingId, second, "Vežbe", 1),
            new MaterialFolder(second, OfferingId, first, "Vežba 1", 1)
        ]);

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_RepeatedFolderId_ReturnsInvalidStructure()
    {
        var folder = Folder("Vežbe");

        var result = await HandleAsync([folder, new MaterialFolder(folder.Id, OfferingId, folder.Id, "Vežbe 2", 1)]);

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_MaterialInUnknownFolder_ReturnsInvalidStructure()
    {
        var material = await AddMaterialAsync("Zadaci");

        var result = await HandleAsync([], new MaterialPlacement(material.Id, Guid.NewGuid()));

        AssertFailure(result, "struktura.neispravna");
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndNothingIsRead()
    {
        var materials = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var structure = new Mock<IMaterialStructureReader>(MockBehavior.Strict);
        var handler = new GetMaterialStructureForStaffHandler(
            materials.Object,
            structure.Object,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        var result = await handler.HandleAsync(new GetMaterialStructureForStaffQuery(Guid.NewGuid(), OfferingId));

        AssertFailure(result, "materijal.pristup_odbijen");
        materials.VerifyNoOtherCalls();
        structure.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledWithoutAskingStaff()
    {
        var staff = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);
        var handler = new GetMaterialStructureForStaffHandler(
            _materials,
            ReaderReturning(MaterialResult<MaterialStructureData>.Success(MaterialStructureData.Empty)),
            staff.Object);

        var result = await handler.HandleAsync(
            new GetMaterialStructureForStaffQuery(TeacherId, OfferingId),
            new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan");
        staff.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_StructureReaderFails_ReturnsItsError()
    {
        var handler = new GetMaterialStructureForStaffHandler(
            _materials,
            ReaderReturning(MaterialResult<MaterialStructureData>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", MaterialStructureData.Empty)),
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        var result = await handler.HandleAsync(new GetMaterialStructureForStaffQuery(TeacherId, OfferingId));

        AssertFailure(result, "zahtev.otkazan");
    }
}
