using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum fascikli, ST-010, US-10: nedeljivo uklanjanje fascikle,
/// greške kao MaterialResult (ADR-0005).
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialFolderRepositoryRemoveTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _repository = null!;

    [SetUp]
    public void SetUp() => _repository = new InMemoryMaterialFolderRepository();

    private async Task<MaterialFolder> AddAsync(string name, int sortOrder, Guid parentId = default)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), OfferingId, parentId, name, sortOrder);
        Assert.That((await _repository.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    [Test]
    public async Task RemoveAsync_RemovesOnlyThatFolderAndKeepsOrderOfOthers()
    {
        var first = await AddAsync("Predavanja", 0);
        var removed = await AddAsync("Vežbe", 1);
        var last = await AddAsync("Ispiti", 2);

        var result = await _repository.RemoveAsync(removed.Id);

        Assert.That(result.IsSuccess, Is.True);
        var remaining = (await _repository.ListByOfferingAsync(OfferingId)).Value;
        Assert.That(remaining.OrderBy(f => f.SortOrder), Is.EqualTo(new[] { first, last }));
        Assert.That(remaining.Max(f => f.SortOrder), Is.EqualTo(2));
    }

    [Test]
    public async Task RemoveAsync_FreesNameAndPlaceOnLevel()
    {
        var removed = await AddAsync("Vežbe", 0);
        await _repository.RemoveAsync(removed.Id);

        var added = await _repository.AddAsync(new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 0));

        Assert.That(added.IsSuccess, Is.True);
    }

    [Test]
    public async Task RemoveAsync_FolderWithSubfolder_IsRejectedUntilSubfolderIsRemoved()
    {
        var parent = await AddAsync("Vežbe", 0);
        var child = await AddAsync("Vežba 1", 0, parent.Id);

        var rejected = await _repository.RemoveAsync(parent.Id);

        Assert.That(rejected.IsFailure, Is.True);
        Assert.That(rejected.Error.Code, Is.EqualTo("fascikla.nije_prazna"));
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Is.EquivalentTo(new[] { parent, child }));

        Assert.That((await _repository.RemoveAsync(child.Id)).IsSuccess, Is.True);
        Assert.That((await _repository.RemoveAsync(parent.Id)).IsSuccess, Is.True);
    }

    // Uspeva ili dodavanje podfascikle ili uklanjanje nadređene, pa podfascikla nikad ne ostaje bez nadređene.
    [Test]
    public async Task RemoveAsync_WhileSubfolderIsAdded_ExactlyOneSucceeds()
    {
        for (var i = 0; i < 100; i++)
        {
            var parent = await AddAsync($"Vežbe {i}", i);
            var child = new MaterialFolder(Guid.NewGuid(), OfferingId, parent.Id, "Vežba 1", 0);

            var results = await Task.WhenAll(
                Task.Run(() => _repository.RemoveAsync(parent.Id)),
                Task.Run(() => _repository.AddAsync(child)));

            Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
            Assert.That(
                results.Single(r => r.IsFailure).Error.Code,
                Is.EqualTo(results[0].IsFailure ? "fascikla.nije_prazna" : "fascikla.nije_pronadjena"));
        }
    }

    [Test]
    public async Task RemoveAsync_UnknownFolder_ReturnsNotFoundAndChangesNothing()
    {
        await AddAsync("Vežbe", 0);

        var result = await _repository.RemoveAsync(Guid.NewGuid());

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That((await _repository.ListByOfferingAsync(OfferingId)).Value, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task RemoveAsync_SecondRemoval_ReturnsNotFound()
    {
        var folder = await AddAsync("Vežbe", 0);
        await _repository.RemoveAsync(folder.Id);

        var result = await _repository.RemoveAsync(folder.Id);

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
    }

    [Test]
    public async Task RemoveAsync_CancelledRequest_ChangesNothing()
    {
        var folder = await AddAsync("Vežbe", 0);

        var result = await _repository.RemoveAsync(folder.Id, new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That((await _repository.GetByIdAsync(folder.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task RemoveAsync_TwoConcurrentRemovals_OnlyOneSucceeds()
    {
        var folder = await AddAsync("Vežbe", 0);

        var results = await Task.WhenAll(
            Task.Run(() => _repository.RemoveAsync(folder.Id)),
            Task.Run(() => _repository.RemoveAsync(folder.Id)));

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
        Assert.That(results.Single(r => r.IsFailure).Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
    }
}
