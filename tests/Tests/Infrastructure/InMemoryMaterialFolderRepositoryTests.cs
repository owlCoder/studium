using NUnit.Framework;
using Domain.Materials;
using Infrastructure.Materials;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum fascikli (ST-010): nivoi, jedinstvenost naziva i mesta
/// i greške kao MaterialResult (ADR-0005).
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialFolderRepositoryTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _repository = null!;

    [SetUp]
    public void SetUp() => _repository = new InMemoryMaterialFolderRepository();

    private static MaterialFolder Folder(string name, int sortOrder, Guid parentId = default, Guid? offeringId = null) =>
        new(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);

    private async Task<IReadOnlyList<MaterialFolder>> ListAsync(Guid parentId = default) =>
        (await _repository.ListByParentAsync(OfferingId, parentId)).Value;

    [Test]
    public async Task ListByParentAsync_ReturnsOnlyFoldersOfThatOfferingAndLevel()
    {
        var root = Folder("Vežbe", 0);
        var child = Folder("Vežba 1", 0, parentId: root.Id);
        var otherOffering = Folder("Vežbe", 0, offeringId: Guid.NewGuid());
        foreach (var folder in new[] { root, child, otherOffering })
            Assert.That((await _repository.AddAsync(folder)).IsSuccess, Is.True);

        Assert.That(await ListAsync(), Is.EqualTo(new[] { root }));
        Assert.That(await ListAsync(root.Id), Is.EqualTo(new[] { child }));
    }

    [Test]
    public async Task ListByOfferingAsync_ReturnsAllLevelsOfThatOffering()
    {
        var root = Folder("Vežbe", 0);
        var child = Folder("Vežba 1", 0, parentId: root.Id);
        var unknownParent = Folder("Vežba 2", 0, parentId: Guid.NewGuid());
        var otherOffering = Folder("Vežbe", 0, offeringId: Guid.NewGuid());
        foreach (var folder in new[] { root, child, unknownParent, otherOffering })
            Assert.That((await _repository.AddAsync(folder)).IsSuccess, Is.True);

        var result = await _repository.ListByOfferingAsync(OfferingId);

        Assert.That(result.Value, Is.EquivalentTo(new[] { root, child, unknownParent }));
    }

    [Test]
    public async Task ListByOfferingAsync_CancelledRequest_ReturnsCancelled()
    {
        var result = await _repository.ListByOfferingAsync(OfferingId, new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(result.Value, Is.Empty);
    }

    [Test]
    public async Task AddAsync_DuplicateId_ReturnsErrorAndKeepsOriginal()
    {
        var original = Folder("Vežbe", 0);
        await _repository.AddAsync(original);

        var result = await _repository.AddAsync(
            new MaterialFolder(original.Id, OfferingId, MaterialFolder.RootId, "Predavanja", 1));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.duplikat"));
        Assert.That(await ListAsync(), Is.EqualTo(new[] { original }));
    }

    [TestCase(" vežbe ", 1, "fascikla.naziv_zauzet")]
    [TestCase("Predavanja", 0, "fascikla.redosled_zauzet")]
    public async Task AddAsync_TakenNameOrPosition_ReturnsErrorAndSavesNothing(
        string name, int sortOrder, string expectedCode)
    {
        var original = Folder("Vežbe", 0);
        await _repository.AddAsync(original);

        var result = await _repository.AddAsync(Folder(name, sortOrder));

        Assert.That(result.IsFailure, Is.True);
        Assert.That(result.Error.Code, Is.EqualTo(expectedCode));
        Assert.That(await ListAsync(), Is.EqualTo(new[] { original }));
    }

    [Test]
    public async Task CancelledRequest_ReturnsCancelledAndSavesNothing()
    {
        var cancelled = new CancellationToken(canceled: true);

        var added = await _repository.AddAsync(Folder("Vežbe", 0), cancelled);
        var listed = await _repository.ListByParentAsync(OfferingId, MaterialFolder.RootId, cancelled);

        Assert.That(added.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(listed.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That(listed.Value, Is.Empty);
        Assert.That(await ListAsync(), Is.Empty);
    }

    [Test]
    public async Task AddAsync_ConcurrentSameName_SavesExactlyOne()
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 50)
            .Select(i => Task.Run(() => _repository.AddAsync(Folder("Vežbe", i)))));

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
        Assert.That(results.Where(r => r.IsFailure).Select(r => r.Error.Code),
            Is.All.EqualTo("fascikla.naziv_zauzet"));
        Assert.That(await ListAsync(), Has.Count.EqualTo(1));
    }
}
