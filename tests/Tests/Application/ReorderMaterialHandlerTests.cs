using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Promena redosleda materijala u fascikli (ST-010, US-09): zamena mesta, granice nivoa,
/// nezavisnost nivoa i pravo pristupa (ST-005). Odbijen zahtev ništa ne menja.
/// </summary>
[TestFixture]
public sealed class ReorderMaterialHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;
    private ReorderMaterialHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
        _handler = new ReorderMaterialHandler(
            _materials, new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));
    }

    private Task<Material> AddAsync(string name, Guid folderId = default) =>
        AddToOfferingAsync(OfferingId, name, folderId);

    private async Task<Material> AddToOfferingAsync(Guid offeringId, string name, Guid folderId = default)
    {
        var material = new Material(Guid.NewGuid(), offeringId, name, string.Empty, folderId);
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private async Task<MaterialFolder> AddFolderAsync(string name, int sortOrder)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, name, sortOrder);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private Task<MaterialResult<Unit>> ReorderAsync(Material material, ReorderDirection direction) =>
        _handler.HandleAsync(new ReorderMaterialCommand(TeacherId, material.Id, direction));

    private Task<string[]> NamesAsync(Guid folderId = default) => NamesInOfferingAsync(OfferingId, folderId);

    private async Task<string[]> NamesInOfferingAsync(Guid offeringId, Guid folderId = default) =>
        (await _materials.ListByOfferingAsync(offeringId)).Value
            .Where(m => m.FolderId == folderId)
            .OrderBy(m => m.SortOrder)
            .Select(m => m.Name)
            .ToArray();

    [Test]
    public async Task HandleAsync_Up_SwapsWithPreviousMaterial()
    {
        await AddAsync("A");
        await AddAsync("B");
        var last = await AddAsync("C");

        var result = await ReorderAsync(last, ReorderDirection.Up);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "C", "B" }));
    }

    [Test]
    public async Task HandleAsync_Down_SwapsWithNextMaterial()
    {
        var first = await AddAsync("A");
        await AddAsync("B");
        await AddAsync("C");

        var result = await ReorderAsync(first, ReorderDirection.Down);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "B", "A", "C" }));
    }

    // Posle premeštanja srednjeg materijala (US-06) u brojevima ostaje rupa.
    [Test]
    public async Task HandleAsync_GapInSortOrder_SwapsWithNearestMaterial()
    {
        var folder = await AddFolderAsync("Vežbe", 0);
        await AddAsync("A");
        var middle = await AddAsync("B");
        var last = await AddAsync("C");
        Assert.That((await _materials.MoveAsync(middle, folder.Id)).IsSuccess, Is.True);

        var result = await ReorderAsync(last, ReorderDirection.Up);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "C", "A" }));
    }

    [TestCase(ReorderDirection.Up, "Materijal je već prvi na svom nivou.")]
    [TestCase(ReorderDirection.Down, "Materijal je već poslednji na svom nivou.")]
    public async Task HandleAsync_AtEdgeOfLevel_IsRejectedAndChangesNothing(ReorderDirection direction, string message)
    {
        var first = await AddAsync("A");
        var last = await AddAsync("B");

        var result = await ReorderAsync(direction == ReorderDirection.Up ? first : last, direction);

        Assert.That(result.Error.Code, Is.EqualTo("materijal.na_granici_nivoa"));
        Assert.That(result.Error.Message, Is.EqualTo(message));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
    }

    // Fascikle na istom nivou nisu susedi materijala: imaju odvojen redosled.
    [Test]
    public async Task HandleAsync_OnlyMaterialNextToFolders_IsRejectedAndFoldersKeepPlaces()
    {
        await AddFolderAsync("Predavanja", 0);
        await AddFolderAsync("Vežbe", 1);
        var material = await AddAsync("A");

        var up = await ReorderAsync(material, ReorderDirection.Up);
        var down = await ReorderAsync(material, ReorderDirection.Down);

        Assert.That(up.Error.Code, Is.EqualTo("materijal.na_granici_nivoa"));
        Assert.That(down.Error.Code, Is.EqualTo("materijal.na_granici_nivoa"));
        var folders = (await _folders.ListByOfferingAsync(OfferingId)).Value.OrderBy(f => f.SortOrder);
        Assert.That(folders.Select(f => f.Name), Is.EqualTo(new[] { "Predavanja", "Vežbe" }));
    }

    [Test]
    public async Task HandleAsync_DoesNotAffectOtherLevelsAndOfferings()
    {
        var folder = await AddFolderAsync("Vežbe", 0);
        await AddAsync("A");
        await AddAsync("B");
        await AddAsync("Zadaci", folder.Id);
        var second = await AddAsync("Primeri", folder.Id);
        await AddToOfferingAsync(OtherOfferingId, "X");
        await AddToOfferingAsync(OtherOfferingId, "Y");

        await ReorderAsync(second, ReorderDirection.Up);

        Assert.That(await NamesAsync(folder.Id), Is.EqualTo(new[] { "Primeri", "Zadaci" }));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
        Assert.That(await NamesInOfferingAsync(OtherOfferingId), Is.EqualTo(new[] { "X", "Y" }));
    }

    [Test]
    public async Task HandleAsync_UserNotStaffOrEmpty_IsDeniedAndChangesNothing()
    {
        await AddAsync("A");
        var last = await AddAsync("B");

        foreach (var userId in new[] { Guid.NewGuid(), Guid.Empty })
        {
            var result = await _handler.HandleAsync(
                new ReorderMaterialCommand(userId, last.Id, ReorderDirection.Up));

            Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        }

        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
    }

    // Pravo se proverava nad izvođenjem materijala: osoblje jednog izvođenja ne menja drugo.
    [Test]
    public async Task HandleAsync_MaterialOfOtherOffering_IsDeniedAndChangesNothing()
    {
        await AddToOfferingAsync(OtherOfferingId, "X");
        var last = await AddToOfferingAsync(OtherOfferingId, "Y");

        var result = await ReorderAsync(last, ReorderDirection.Up);

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        Assert.That(await NamesInOfferingAsync(OtherOfferingId), Is.EqualTo(new[] { "X", "Y" }));
    }

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(
            new ReorderMaterialCommand(TeacherId, Guid.NewGuid(), ReorderDirection.Up));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ChangesNothing()
    {
        await AddAsync("A");
        var last = await AddAsync("B");

        var result = await _handler.HandleAsync(
            new ReorderMaterialCommand(TeacherId, last.Id, ReorderDirection.Up),
            new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
    }
}
