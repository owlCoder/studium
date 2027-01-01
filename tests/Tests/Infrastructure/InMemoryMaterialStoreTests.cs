using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Fascikle i materijali nad zajedničkim skladištem (ST-010, US-05, US-06 i US-10): materijal nikada
/// ne ostaje u fascikli koja ne postoji, ni kada se ona uklanja u isto vreme.
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialStoreTests
{
    // Preplitanje niti zavisi od rasporeda, pa se slučaj ponavlja.
    private const int Repetitions = 2000;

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

    private async Task<MaterialFolder> AddFolderAsync(Guid offeringId)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId, MaterialFolder.RootId, "Vežbe", 0);
        Assert.That((await _folders.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    private static Material NewMaterial(Guid offeringId, Guid folderId) =>
        new(Guid.NewGuid(), offeringId, "Skripta", string.Empty, folderId);

    private async Task<Material> AddMaterialAsync(Guid offeringId, Guid folderId = default)
    {
        var material = NewMaterial(offeringId, folderId);
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    // Obe radnje kreću u istom trenutku. Uspeva tačno jedna, a struktura izvođenja ostaje ispravna.
    private async Task AssertExactlyOneSucceedsAsync(
        Guid offeringId,
        Guid removedFolderId,
        Func<Task<MaterialResult<Unit>>> placeMaterial)
    {
        using var start = new Barrier(participantCount: 2);
        Task<MaterialResult<Unit>> Run(Func<Task<MaterialResult<Unit>>> action) => Task.Run(() =>
        {
            start.SignalAndWait();
            return action();
        });

        var results = await Task.WhenAll(Run(() => _folders.RemoveAsync(removedFolderId)), Run(placeMaterial));

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
        Assert.That(
            results.Single(r => r.IsFailure).Error.Code,
            Is.EqualTo(results[0].IsFailure ? "fascikla.nije_prazna" : "fascikla.nije_pronadjena"));
        var structure = MaterialStructureTree.Build(
            (await _folders.ListByOfferingAsync(offeringId)).Value,
            (await _materials.ListByOfferingAsync(offeringId)).Value);
        Assert.That(structure.IsSuccess, Is.True);
    }

    [Test]
    public async Task RemoveFolder_WhileMaterialIsAddedToIt_ExactlyOneSucceeds()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var offeringId = Guid.NewGuid();
            var folder = await AddFolderAsync(offeringId);
            var material = NewMaterial(offeringId, folder.Id);

            await AssertExactlyOneSucceedsAsync(offeringId, folder.Id, () => _materials.AddAsync(material));
        }
    }

    [Test]
    public async Task RemoveFolder_WhileMaterialIsMovedToIt_ExactlyOneSucceeds()
    {
        for (var i = 0; i < Repetitions; i++)
        {
            var offeringId = Guid.NewGuid();
            var folder = await AddFolderAsync(offeringId);
            var material = await AddMaterialAsync(offeringId);

            await AssertExactlyOneSucceedsAsync(offeringId, folder.Id, () => _materials.MoveAsync(material, folder.Id));
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task AddMaterial_ToMissingFolderOrFolderOfOtherOffering_IsRejected(bool folderOfOtherOffering)
    {
        var folderId = folderOfOtherOffering ? (await AddFolderAsync(Guid.NewGuid())).Id : Guid.NewGuid();

        var result = await _materials.AddAsync(NewMaterial(OfferingId, folderId));

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That((await _materials.ListByOfferingAsync(OfferingId)).Value, Is.Empty);
    }

    // I čuvanje obične izmene proverava fasciklu, pa se pravilo ne može zaobići bez MoveAsync.
    [Test]
    public async Task UpdateMaterial_WithMissingFolder_IsRejectedAndChangesNothing()
    {
        var material = await AddMaterialAsync(OfferingId);
        material.MoveToFolder(Guid.NewGuid(), sortOrder: 0);

        var result = await _materials.UpdateAsync(material);

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
        Assert.That((await _materials.GetByIdAsync(material.Id)).Value.FolderId, Is.EqualTo(MaterialFolder.RootId));
    }

    [Test]
    public async Task MoveMaterial_ChangesStoredFolderButNotGivenCopy()
    {
        var folder = await AddFolderAsync(OfferingId);
        var material = await AddMaterialAsync(OfferingId);

        var result = await _materials.MoveAsync(material, folder.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _materials.GetByIdAsync(material.Id)).Value.FolderId, Is.EqualTo(folder.Id));
        Assert.That(material.FolderId, Is.EqualTo(MaterialFolder.RootId));
    }

    [Test]
    public async Task MoveMaterial_StaleCopy_IsRejectedAndChangesNothing()
    {
        var folder = await AddFolderAsync(OfferingId);
        var stale = await AddMaterialAsync(OfferingId);
        var current = (await _materials.GetByIdAsync(stale.Id)).Value;
        current.Publish();
        await _materials.UpdateAsync(current);

        var result = await _materials.MoveAsync(stale, folder.Id);

        Assert.That(result.Error.Code, Is.EqualTo("materijal.zastarela_verzija"));
        var stored = (await _materials.GetByIdAsync(stale.Id)).Value;
        Assert.That(stored.FolderId, Is.EqualTo(MaterialFolder.RootId));
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    [Test]
    public async Task MoveMaterial_CancelledRequest_ChangesNothing()
    {
        var folder = await AddFolderAsync(OfferingId);
        var material = await AddMaterialAsync(OfferingId);

        var result = await _materials.MoveAsync(material, folder.Id, new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That((await _materials.GetByIdAsync(material.Id)).Value.FolderId, Is.EqualTo(MaterialFolder.RootId));
    }
}
