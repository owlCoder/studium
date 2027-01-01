using Application.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-010, struktura za studenta: stablo dobija samo student upisan na izvođenje (ST-006),
/// a u njemu su samo objavljeni materijali.
/// </summary>
[TestFixture]
public sealed class GetMaterialStructureForStudentHandlerTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();
    private static readonly Guid StudentId = Guid.NewGuid();
    private static readonly Guid EndedStudentId = Guid.NewGuid();
    private static readonly Guid OtherOfferingStudentId = Guid.NewGuid();
    private static readonly Guid TeacherId = Guid.NewGuid();

    private IMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;

    [SetUp]
    public void SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
    }

    private Task<MaterialResult<MaterialFolderNode>> HandleAsync(
        Guid userId,
        Guid? offeringId = null,
        CancellationToken cancellationToken = default)
    {
        var memberships = new InMemoryMembershipReader(
        [
            new OfferingMembership(StudentId, OfferingId, MembershipKind.Student, true),
            new OfferingMembership(EndedStudentId, OfferingId, MembershipKind.Student, false),
            new OfferingMembership(OtherOfferingStudentId, OtherOfferingId, MembershipKind.Student, true),
            new OfferingMembership(TeacherId, OfferingId, MembershipKind.Teacher, true)
        ]);

        return new GetMaterialStructureForStudentHandler(_materials, _folders, memberships)
            .HandleAsync(
                new GetMaterialStructureForStudentQuery(userId, offeringId ?? OfferingId),
                cancellationToken);
    }

    private async Task<MaterialFolder> AddFolderAsync(string name, Guid parentId = default, Guid? offeringId = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, 0);
        await _folders.AddAsync(folder);
        return folder;
    }

    private async Task<Material> AddMaterialAsync(string name, Guid folderId, bool publish = true)
    {
        var material = new Material(Guid.NewGuid(), OfferingId, name, "", folderId);
        if (publish)
            material.Publish();
        await _materials.AddAsync(material);
        return material;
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

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_EnrolledStudent_GetsFolderTreeWithPublishedMaterials()
    {
        var parent = await AddFolderAsync("Vežbe");
        var child = await AddFolderAsync("Vežba 1", parent.Id);
        var inRoot = await AddMaterialAsync("Plan rada", folderId: MaterialFolder.RootId);
        var inChild = await AddMaterialAsync("Zadaci", child.Id);

        var result = await HandleAsync(StudentId);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        var folder = result.Value.Folders.Single();
        var subfolder = folder.Folders.Single();
        Assert.Multiple(() =>
        {
            Assert.That(folder.Id, Is.EqualTo(parent.Id));
            Assert.That(subfolder.Id, Is.EqualTo(child.Id));
            Assert.That(subfolder.Materials.Select(m => m.Id), Is.EqualTo(new[] { inChild.Id }));
            Assert.That(result.Value.Materials.Select(m => m.Id), Is.EqualTo(new[] { inRoot.Id }));
        });
    }

    [Test]
    public async Task HandleAsync_DraftMaterial_IsNotInTree()
    {
        var folder = await AddFolderAsync("Vežbe");
        await AddMaterialAsync("Nacrt", folder.Id, publish: false);

        var result = await HandleAsync(StudentId);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.Folders.Single().Materials, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_WithdrawnMaterial_IsNotInTree()
    {
        var folder = await AddFolderAsync("Vežbe");
        var material = await AddMaterialAsync("Povučen", folder.Id);
        material.Withdraw();
        Assert.That((await _materials.UpdateAsync(material)).IsSuccess, Is.True);

        var result = await HandleAsync(StudentId);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.Folders.Single().Materials, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_HiddenMaterialsInRoot_AreNotInTree()
    {
        var published = await AddMaterialAsync("Plan rada", folderId: MaterialFolder.RootId);
        await AddMaterialAsync("Nacrt", folderId: MaterialFolder.RootId, publish: false);
        var withdrawn = await AddMaterialAsync("Povučen", folderId: MaterialFolder.RootId);
        withdrawn.Withdraw();
        Assert.That((await _materials.UpdateAsync(withdrawn)).IsSuccess, Is.True);

        var result = await HandleAsync(StudentId);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.Materials.Select(m => m.Id), Is.EqualTo(new[] { published.Id }));
    }

    // Negativno ponašanje

    [Test]
    public async Task HandleAsync_UserWithoutActiveStudentMembership_IsDenied()
    {
        await AddFolderAsync("Vežbe");

        foreach (var userId in new[] { EndedStudentId, OtherOfferingStudentId, TeacherId, Guid.NewGuid(), Guid.Empty })
            AssertFailure(await HandleAsync(userId), "fascikla.pristup_odbijen");
    }

    [Test]
    public async Task HandleAsync_StudentAsksForAnotherOffering_IsDenied()
    {
        await AddFolderAsync("Vežbe", offeringId: OtherOfferingId);

        AssertFailure(await HandleAsync(StudentId, OtherOfferingId), "fascikla.pristup_odbijen");
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelled()
    {
        var result = await HandleAsync(StudentId, cancellationToken: new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan");
    }

    // Granični slučaj

    // Skriven materijal se izostavlja pre sastavljanja stabla, pa ni njegova neispravna
    // fascikla ne utiče na odgovor studentu.
    [Test]
    public async Task HandleAsync_HiddenMaterialInMissingFolder_DoesNotBreakTree()
    {
        await AddFolderAsync("Vežbe");
        // Skladište ne prima materijal u nepostojećoj fascikli, pa neispravne podatke daje mock.
        var materials = new Mock<IMaterialRepository>();
        materials
            .Setup(r => r.ListByOfferingAsync(OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<IReadOnlyList<Material>>.Success(
                [new Material(Guid.NewGuid(), OfferingId, "Nacrt", "", Guid.NewGuid())]));
        _materials = materials.Object;

        var result = await HandleAsync(StudentId);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.Folders.Single().Materials, Is.Empty);
    }

    [Test]
    public async Task HandleAsync_OfferingWithoutContent_ReturnsEmptyTree()
    {
        var result = await HandleAsync(StudentId);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.IsEmpty, Is.True);
    }
}
