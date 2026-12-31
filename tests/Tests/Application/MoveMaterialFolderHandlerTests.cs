using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// Premeštanje fascikle (ST-010, US-08): sadržaj ide zajedno sa fasciklom, ciklus se odbija,
/// a proveravaju se i naziv, izvođenje i pravo pristupa (ST-005). Odbijen zahtev ništa ne menja.
/// </summary>
[TestFixture]
public sealed class MoveMaterialFolderHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();
    private static readonly Guid OtherOfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _folders = null!;
    private MoveMaterialFolderHandler _handler = null!;
    private MaterialFolder _lectures = null!;
    private MaterialFolder _exercises = null!;
    private MaterialFolder _exercise1 = null!;
    private MaterialFolder _solutions = null!;

    // Koren: Predavanja (0), Vežbe (1) > Vežba 1 (0) > Rešenja (0).
    [SetUp]
    public async Task SetUp()
    {
        _folders = new InMemoryMaterialFolderRepository();
        // Nastavnik je osoblje na oba izvođenja, da bi odbijanje tuđeg odredišta zavisilo samo od izvođenja.
        _handler = new MoveMaterialFolderHandler(
            _folders,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId), (TeacherId, OtherOfferingId)]));
        _lectures = await AddAsync("Predavanja", 0, MaterialFolder.RootId);
        _exercises = await AddAsync("Vežbe", 1, MaterialFolder.RootId);
        _exercise1 = await AddAsync("Vežba 1", 0, _exercises.Id);
        _solutions = await AddAsync("Rešenja", 0, _exercise1.Id);
    }

    private async Task<MaterialFolder> AddAsync(string name, int sortOrder, Guid parentId)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, parentId, name, sortOrder);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private Task<MaterialResult<Unit>> MoveAsync(Guid folderId, Guid targetId) =>
        _handler.HandleAsync(new MoveMaterialFolderCommand(TeacherId, folderId, targetId));

    private async Task<MaterialFolder> SavedAsync(MaterialFolder folder) =>
        (await _folders.GetByIdAsync(folder.Id)).Value;

    private async Task<string[]> SnapshotAsync() =>
        (await _folders.ListByOfferingAsync(OfferingId)).Value
            .Select(f => $"{f.Id}|{f.ParentFolderId}|{f.Name}|{f.SortOrder}")
            .Order()
            .ToArray();

    private async Task AssertRejectedAsync(Func<Task<MaterialResult<Unit>>> move, string code, string message)
    {
        var before = await SnapshotAsync();

        var result = await move();

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo(code));
        Assert.That(result.Error.Message, Is.EqualTo(message));
        Assert.That(await SnapshotAsync(), Is.EqualTo(before));
    }

    [Test]
    public async Task HandleAsync_MovesFolderWithSubfoldersAndMaterials()
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Zadaci", string.Empty, _solutions.Id);

        var result = await MoveAsync(_exercise1.Id, _lectures.Id);

        Assert.That(result.IsSuccess, Is.True);
        var all = (await _folders.ListByOfferingAsync(OfferingId)).Value;
        var tree = MaterialStructureTree.Build(all, [material]);
        Assert.That(tree.IsSuccess, Is.True);
        var moved = tree.Value.Folders.Single(f => f.Id == _lectures.Id).Folders.Single();
        Assert.Multiple(() =>
        {
            Assert.That(moved.Id, Is.EqualTo(_exercise1.Id));
            Assert.That(moved.Folders.Single().Id, Is.EqualTo(_solutions.Id));
            Assert.That(moved.Folders.Single().Materials.Single().Id, Is.EqualTo(material.Id));
            Assert.That(tree.Value.Folders.Single(f => f.Id == _exercises.Id).Folders, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_ToRoot_PutsFolderInLastPlace()
    {
        var result = await MoveAsync(_exercise1.Id, MaterialFolder.RootId);

        Assert.That(result.IsSuccess, Is.True);
        var saved = await SavedAsync(_exercise1);
        Assert.That(saved.ParentFolderId, Is.EqualTo(MaterialFolder.RootId));
        Assert.That(saved.SortOrder, Is.EqualTo(2));
    }

    // Posle uklanjanja fascikle (US-10) u brojevima ostaje rupa, pa broj fascikli nije slobodno mesto.
    [Test]
    public async Task HandleAsync_GapInSortOrder_StillPutsFolderInLastPlace()
    {
        await AddAsync("Uvod", 5, _lectures.Id);

        await MoveAsync(_exercise1.Id, _lectures.Id);

        Assert.That((await SavedAsync(_exercise1)).SortOrder, Is.EqualTo(6));
    }

    [Test]
    public async Task HandleAsync_AlreadyOnThatLevel_SucceedsAndKeepsPlace()
    {
        var before = await SnapshotAsync();

        var result = await MoveAsync(_lectures.Id, MaterialFolder.RootId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(await SnapshotAsync(), Is.EqualTo(before));
    }

    // Poslovni scenario, korak 8.
    [Test]
    public Task HandleAsync_ExercisesIntoExercise1_IsRejected() =>
        AssertRejectedAsync(
            () => MoveAsync(_exercises.Id, _exercise1.Id),
            "fascikla.ciklus",
            "Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu.");

    [Test]
    public Task HandleAsync_IntoDeeperDescendant_IsRejected() =>
        AssertRejectedAsync(
            () => MoveAsync(_exercises.Id, _solutions.Id),
            "fascikla.ciklus",
            "Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu.");

    [Test]
    public Task HandleAsync_IntoItself_IsRejected() =>
        AssertRejectedAsync(
            () => MoveAsync(_exercises.Id, _exercises.Id),
            "fascikla.ciklus",
            "Fascikla ne može da se premesti u samu sebe ni u svoju podfasciklu.");

    [Test]
    public async Task HandleAsync_NameTakenOnNewLevel_IsRejected()
    {
        await AddAsync("vežba 1", 0, _lectures.Id);

        await AssertRejectedAsync(
            () => MoveAsync(_exercise1.Id, _lectures.Id),
            "fascikla.naziv_zauzet",
            "Fascikla sa tim nazivom već postoji na ovom nivou.");
    }

    [Test]
    public async Task HandleAsync_TargetInOtherOffering_IsRejectedAsMissing()
    {
        var foreign = new MaterialFolder(Guid.NewGuid(), OtherOfferingId, MaterialFolder.RootId, "Tuđa", 0);
        await _folders.AddAsync(foreign);

        await AssertRejectedAsync(
            () => MoveAsync(_exercise1.Id, foreign.Id),
            "fascikla.nije_pronadjena",
            "Odredišna fascikla ne postoji.");
    }

    [Test]
    public Task HandleAsync_UnknownTarget_IsRejected() =>
        AssertRejectedAsync(
            () => MoveAsync(_exercise1.Id, Guid.NewGuid()),
            "fascikla.nije_pronadjena",
            "Odredišna fascikla ne postoji.");

    [Test]
    public Task HandleAsync_UnknownFolder_IsRejected() =>
        AssertRejectedAsync(
            () => MoveAsync(Guid.NewGuid(), _lectures.Id),
            "fascikla.nije_pronadjena",
            "Fascikla ne postoji.");

    // Pravo se proverava pre odredišta, pa korisnik bez prava ne saznaje ništa o strukturi.
    [Test]
    public async Task HandleAsync_UserNotStaff_IsDenied()
    {
        foreach (var userId in new[] { Guid.NewGuid(), Guid.Empty })
        {
            await AssertRejectedAsync(
                () => _handler.HandleAsync(new MoveMaterialFolderCommand(userId, _exercises.Id, _exercise1.Id)),
                "fascikla.pristup_odbijen",
                "Samo nastavno osoblje izvođenja može premestiti fasciklu.");
        }
    }

    [Test]
    public Task HandleAsync_CancelledRequest_ChangesNothing() =>
        AssertRejectedAsync(
            () => _handler.HandleAsync(
                new MoveMaterialFolderCommand(TeacherId, _exercise1.Id, _lectures.Id),
                new CancellationToken(canceled: true)),
            "zahtev.otkazan",
            "Zahtev je otkazan.");
}
