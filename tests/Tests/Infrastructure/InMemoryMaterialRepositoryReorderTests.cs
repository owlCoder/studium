using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum materijala, ST-010, US-09: mesto dodeljuje skladište, a izbor mesta i
/// zamena su nedeljivi, pa istovremeni zahtevi ne ostavljaju dva materijala na istom mestu.
/// Pravila pomeranja i greške pokriva <c>ReorderMaterialHandlerTests</c>.
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialRepositoryReorderTests
{
    // Preplitanje niti zavisi od rasporeda, pa se svaki slučaj ponavlja.
    private const int Repetitions = 2000;

    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;

    [SetUp]
    public void SetUp() => CreateStore();

    private void CreateStore()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
    }

    private static Material NewMaterial(string name, Guid folderId = default) =>
        new(Guid.NewGuid(), OfferingId, name, string.Empty, folderId);

    private async Task<Material> AddAsync(string name, Guid folderId = default)
    {
        var material = NewMaterial(name, folderId);
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    // Novo skladište sa materijalima A (0), B (1) i C (2) u korenu.
    private async Task<Material[]> CreateLevelAsync()
    {
        CreateStore();
        return [await AddAsync("A"), await AddAsync("B"), await AddAsync("C")];
    }

    private async Task<MaterialFolder> AddFolderAsync()
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private async Task<Material> LoadAsync(Material material) =>
        (await _materials.GetByIdAsync(material.Id)).Value;

    private async Task<Material[]> LevelAsync(Guid folderId = default) =>
        (await _materials.ListByOfferingAsync(OfferingId)).Value
            .Where(m => m.FolderId == folderId)
            .OrderBy(m => m.SortOrder)
            .ToArray();

    private static string Names(IEnumerable<Material> level) => string.Concat(level.Select(m => m.Name));

    // Obe niti kreću u istom trenutku, da bi se izmene zaista preklopile.
    private static async Task<MaterialResult<Unit>[]> RunTogetherAsync(
        Func<Task<MaterialResult<Unit>>> first,
        Func<Task<MaterialResult<Unit>>> second)
    {
        using var start = new Barrier(participantCount: 2);

        Task<MaterialResult<Unit>> Run(Func<Task<MaterialResult<Unit>>> action) => Task.Run(() =>
        {
            start.SignalAndWait();
            return action();
        });

        return await Task.WhenAll(Run(first), Run(second));
    }

    // --- Mesto pri dodavanju i premeštanju ---

    [Test]
    public async Task AddAsync_GivesLastPlaceOnEachLevelAndKeepsGivenMaterial()
    {
        var folder = await AddFolderAsync();
        await AddAsync("A");
        var second = await AddAsync("B");
        var firstInFolder = await AddAsync("C", folder.Id);

        Assert.That((await LoadAsync(second)).SortOrder, Is.EqualTo(1));
        Assert.That((await LoadAsync(firstInFolder)).SortOrder, Is.Zero);
        Assert.That(second.SortOrder, Is.Zero);
    }

    // Broj materijala (2) bi se poklopio sa zauzetim mestom materijala C.
    [Test]
    public async Task AddAsync_GapInSortOrder_StillGivesLastPlace()
    {
        var level = await CreateLevelAsync();
        var folder = await AddFolderAsync();
        await _materials.MoveAsync(level[0], folder.Id);

        var added = await AddAsync("D");

        Assert.That((await LoadAsync(added)).SortOrder, Is.EqualTo(3));
        Assert.That(Names(await LevelAsync()), Is.EqualTo("BCD"));
    }

    [Test]
    public async Task MoveAsync_ToOtherFolder_GivesLastPlaceThere()
    {
        var level = await CreateLevelAsync();
        var folder = await AddFolderAsync();
        await AddAsync("X", folder.Id);
        await AddAsync("Y", folder.Id);

        var result = await _materials.MoveAsync(level[0], folder.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Names(await LevelAsync(folder.Id)), Is.EqualTo("XYA"));
        Assert.That(Names(await LevelAsync()), Is.EqualTo("BC"));
    }

    [Test]
    public async Task MoveAsync_ToSameFolder_KeepsPlace()
    {
        var level = await CreateLevelAsync();

        var result = await _materials.MoveAsync(level[0], MaterialFolder.RootId);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(Names(await LevelAsync()), Is.EqualTo("ABC"));
    }

    // Mesto određuje samo skladište, pa se obično čuvanje ne može iskoristiti za promenu redosleda.
    [Test]
    public async Task UpdateAsync_ChangedSortOrder_IsIgnored()
    {
        var level = await CreateLevelAsync();
        level[0].ChangeSortOrder(9);

        var result = await _materials.UpdateAsync(level[0]);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await LoadAsync(level[0])).SortOrder, Is.Zero);
    }

    // --- Verzija ---

    [Test]
    public async Task ReorderAsync_IncreasesVersionOfBothMaterialsOnly()
    {
        var level = await CreateLevelAsync();

        await _materials.ReorderAsync(level[0].Id, ReorderDirection.Down);

        Assert.That((await LoadAsync(level[0])).Version, Is.EqualTo(1));
        Assert.That((await LoadAsync(level[1])).Version, Is.EqualTo(1));
        Assert.That((await LoadAsync(level[2])).Version, Is.Zero);
    }

    [TestCase(0)]
    [TestCase(1)]
    public async Task UpdateAsync_CopyLoadedBeforeReorder_IsRejectedAndNewOrderStays(int index)
    {
        var level = await CreateLevelAsync();
        var stale = await LoadAsync(level[index]);
        await _materials.ReorderAsync(level[0].Id, ReorderDirection.Down);

        var result = await _materials.UpdateAsync(stale);

        Assert.That(result.Error.Code, Is.EqualTo("materijal.zastarela_verzija"));
        Assert.That(Names(await LevelAsync()), Is.EqualTo("BAC"));
    }

    // --- Istovremeni zahtevi ---

    // Prvi i poslednji materijal istovremeno menjaju mesto sa istim, srednjim materijalom.
    [Test]
    public async Task ReorderAsync_TwoMaterialsWithSameNeighbor_KeepsPlacesUnique()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var materials = await CreateLevelAsync();

            var results = await RunTogetherAsync(
                () => _materials.ReorderAsync(materials[0].Id, ReorderDirection.Down),
                () => _materials.ReorderAsync(materials[2].Id, ReorderDirection.Up));

            Assert.That(results.All(r => r.IsSuccess), Is.True);
            var level = await LevelAsync();
            Assert.That(level.Select(m => m.SortOrder), Is.EqualTo(new[] { 0, 1, 2 }));
            // Ishod zavisi od toga koje je pomeranje bilo prvo; oba su ispravna.
            Assert.That(Names(level), Is.AnyOf("BCA", "CAB"));
        }
    }

    // Nijedno pomeranje se ne gubi: poslednji materijal posle dva pomeranja gore mora biti prvi.
    [Test]
    public async Task ReorderAsync_SameMaterialMovedTwice_BothMovesAreApplied()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var materials = await CreateLevelAsync();

            var results = await RunTogetherAsync(
                () => _materials.ReorderAsync(materials[2].Id, ReorderDirection.Up),
                () => _materials.ReorderAsync(materials[2].Id, ReorderDirection.Up));

            Assert.That(results.All(r => r.IsSuccess), Is.True);
            Assert.That(Names(await LevelAsync()), Is.EqualTo("CAB"));
        }
    }

    [Test]
    public async Task AddAsync_TwoMaterialsAtOnce_GetDifferentPlaces()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            CreateStore();

            var results = await RunTogetherAsync(
                () => _materials.AddAsync(NewMaterial("A")),
                () => _materials.AddAsync(NewMaterial("B")));

            Assert.That(results.All(r => r.IsSuccess), Is.True);
            Assert.That((await LevelAsync()).Select(m => m.SortOrder), Is.EqualTo(new[] { 0, 1 }));
        }
    }
}
