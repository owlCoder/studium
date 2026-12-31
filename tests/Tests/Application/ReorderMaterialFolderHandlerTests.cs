using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Promena redosleda fascikli na istom nivou (ST-010, US-09): zamena mesta, granice nivoa,
/// nezavisnost nivoa i pravo pristupa (ST-005). Odbijen zahtev ništa ne menja.
/// </summary>
[TestFixture]
public sealed class ReorderMaterialFolderHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _folders = null!;
    private ReorderMaterialFolderHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _folders = new InMemoryMaterialFolderRepository();
        _handler = new ReorderMaterialFolderHandler(
            _folders, new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));
    }

    private async Task<MaterialFolder> AddAsync(
        string name, int sortOrder, Guid parentId = default)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, parentId, name, sortOrder);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private Task<MaterialResult<Unit>> MoveAsync(
        MaterialFolder folder, ReorderDirection direction) =>
        _handler.HandleAsync(new ReorderMaterialFolderCommand(TeacherId, folder.Id, direction));

    private async Task<string[]> NamesAsync(Guid parentId = default) =>
        await NamesInOfferingAsync(OfferingId, parentId);

    private async Task<string[]> NamesInOfferingAsync(Guid offeringId, Guid parentId) =>
        (await _folders.ListByParentAsync(offeringId, parentId)).Value
            .OrderBy(f => f.SortOrder)
            .Select(f => f.Name)
            .ToArray();

    [Test]
    public async Task HandleAsync_Up_SwapsWithPreviousFolder()
    {
        await AddAsync("A", 0);
        await AddAsync("B", 1);
        var last = await AddAsync("C", 2);

        var result = await MoveAsync(last, ReorderDirection.Up);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "C", "B" }));
    }

    [Test]
    public async Task HandleAsync_Down_SwapsWithNextFolder()
    {
        var first = await AddAsync("A", 0);
        await AddAsync("B", 1);
        await AddAsync("C", 2);

        var result = await MoveAsync(first, ReorderDirection.Down);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "B", "A", "C" }));
    }

    // Posle uklanjanja fascikle (US-10) u brojevima ostaje rupa.
    [Test]
    public async Task HandleAsync_GapInSortOrder_SwapsWithNearestFolder()
    {
        await AddAsync("A", 0);
        var last = await AddAsync("C", 5);

        await MoveAsync(last, ReorderDirection.Up);

        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "C", "A" }));
    }

    [TestCase(ReorderDirection.Up, "Fascikla je već prva na svom nivou.")]
    [TestCase(ReorderDirection.Down, "Fascikla je već poslednja na svom nivou.")]
    public async Task HandleAsync_AtEdgeOfLevel_IsRejectedAndChangesNothing(ReorderDirection direction, string message)
    {
        var first = await AddAsync("A", 0);
        var last = await AddAsync("B", 1);

        var result = await MoveAsync(direction == ReorderDirection.Up ? first : last, direction);

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.na_granici_nivoa"));
        Assert.That(result.Error.Message, Is.EqualTo(message));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
    }

    [Test]
    public async Task HandleAsync_DoesNotAffectOtherLevelsAndOfferings()
    {
        var parent = await AddAsync("Vežbe", 0);
        await AddAsync("Ispit", 1);
        await AddAsync("Vežba 1", 0, parent.Id);
        var second = await AddAsync("Vežba 2", 1, parent.Id);
        await _folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OtherOfferingId, MaterialFolder.RootId, "X", 0));
        await _folders.AddAsync(new MaterialFolder(Guid.NewGuid(), OtherOfferingId, MaterialFolder.RootId, "Y", 1));

        await MoveAsync(second, ReorderDirection.Up);

        Assert.That(await NamesAsync(parent.Id), Is.EqualTo(new[] { "Vežba 2", "Vežba 1" }));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "Vežbe", "Ispit" }));
        Assert.That(await NamesInOfferingAsync(OtherOfferingId, MaterialFolder.RootId), Is.EqualTo(new[] { "X", "Y" }));
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndChangesNothing()
    {
        await AddAsync("A", 0);
        var last = await AddAsync("B", 1);

        var result = await _handler.HandleAsync(
            new ReorderMaterialFolderCommand(Guid.NewGuid(), last.Id, ReorderDirection.Up));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.pristup_odbijen"));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
    }

    [Test]
    public async Task HandleAsync_UnknownFolder_ReturnsNotFound()
    {
        var result = await _handler.HandleAsync(
            new ReorderMaterialFolderCommand(TeacherId, Guid.NewGuid(), ReorderDirection.Up));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ChangesNothing()
    {
        await AddAsync("A", 0);
        var last = await AddAsync("B", 1);

        var result = await _handler.HandleAsync(
            new ReorderMaterialFolderCommand(TeacherId, last.Id, ReorderDirection.Up),
            new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(await NamesAsync(), Is.EqualTo(new[] { "A", "B" }));
    }
}
