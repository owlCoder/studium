using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum fascikli, ST-010, US-09: izbor suseda i zamena mesta su nedeljivi,
/// pa istovremena pomeranja ne ostavljaju dve fascikle na istom mestu.
/// Pravila pomeranja i greške pokriva <c>ReorderMaterialFolderHandlerTests</c>.
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialFolderRepositoryReorderTests
{
    // Preplitanje niti zavisi od rasporeda, pa se svaki slučaj ponavlja.
    private const int Repetitions = 2000;

    // Svako ponavljanje ima svoje izvođenje, sa fasciklama A (0), B (1) i C (2) u korenu.
    private static async Task<(InMemoryMaterialFolderRepository Repository, MaterialFolder[] Folders)> CreateLevelAsync()
    {
        var offeringId = Guid.NewGuid();
        var repository = new InMemoryMaterialFolderRepository();
        MaterialFolder[] folders =
        [
            new(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "A", 0),
            new(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "B", 1),
            new(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "C", 2)
        ];

        foreach (var folder in folders)
            Assert.That((await repository.AddAsync(folder)).IsSuccess, Is.True);

        return (repository, folders);
    }

    // Obe niti kreću u istom trenutku, da bi se pomeranja zaista preklopila.
    private static Task<MaterialResult<Unit>[]> RunTogetherAsync(
        Func<Task<MaterialResult<Unit>>> first,
        Func<Task<MaterialResult<Unit>>> second)
    {
        var start = new Barrier(participantCount: 2);

        Task<MaterialResult<Unit>> Run(Func<Task<MaterialResult<Unit>>> move) => Task.Run(() =>
        {
            start.SignalAndWait();
            return move();
        });

        return Task.WhenAll(Run(first), Run(second));
    }

    private static async Task<MaterialFolder[]> LevelAsync(
        InMemoryMaterialFolderRepository repository, Guid offeringId) =>
        (await repository.ListByParentAsync(offeringId, MaterialFolder.RootId)).Value
            .OrderBy(f => f.SortOrder)
            .ToArray();

    // Prva i poslednja fascikla istovremeno menjaju mesto sa istom, srednjom fasciklom.
    [Test]
    public async Task ReorderAsync_TwoFoldersWithSameNeighbor_KeepsPlacesUnique()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var (repository, folders) = await CreateLevelAsync();

            var results = await RunTogetherAsync(
                () => repository.ReorderAsync(folders[0].Id, ReorderDirection.Down),
                () => repository.ReorderAsync(folders[2].Id, ReorderDirection.Up));

            Assert.That(results.All(r => r.IsSuccess), Is.True);
            var level = await LevelAsync(repository, folders[0].CourseOfferingId);
            Assert.That(level.Select(f => f.SortOrder), Is.EqualTo(new[] { 0, 1, 2 }));
            // Ishod zavisi od toga koje je pomeranje bilo prvo; oba su ispravna.
            Assert.That(string.Concat(level.Select(f => f.Name)), Is.AnyOf("BCA", "CAB"));
        }
    }

    // Nijedno pomeranje se ne gubi: poslednja fascikla posle dva pomeranja gore mora biti prva.
    [Test]
    public async Task ReorderAsync_SameFolderMovedTwice_BothMovesAreApplied()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var (repository, folders) = await CreateLevelAsync();

            var results = await RunTogetherAsync(
                () => repository.ReorderAsync(folders[2].Id, ReorderDirection.Up),
                () => repository.ReorderAsync(folders[2].Id, ReorderDirection.Up));

            Assert.That(results.All(r => r.IsSuccess), Is.True);
            var level = await LevelAsync(repository, folders[0].CourseOfferingId);
            Assert.That(level.Select(f => f.SortOrder), Is.EqualTo(new[] { 0, 1, 2 }));
            Assert.That(string.Concat(level.Select(f => f.Name)), Is.EqualTo("CAB"));
        }
    }
}
