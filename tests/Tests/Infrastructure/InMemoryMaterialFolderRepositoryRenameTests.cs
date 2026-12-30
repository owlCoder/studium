using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum fascikli, ST-010, preimenovanje foldera: čitanje po identifikatoru i nedeljivo
/// preimenovanje (jedinstven naziv na nivou, greške kao MaterialResult, ADR-0005).
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialFolderRepositoryRenameTests
{
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialFolderRepository _repository = null!;

    [SetUp]
    public void SetUp() => _repository = new InMemoryMaterialFolderRepository();

    private async Task<MaterialFolder> AddAsync(
        string name, int sortOrder, Guid parentId = default, Guid? offeringId = null)
    {
        var folder = new MaterialFolder(Guid.NewGuid(), offeringId ?? OfferingId, parentId, name, sortOrder);
        Assert.That((await _repository.AddAsync(folder)).IsSuccess, Is.True);
        return folder;
    }

    // --- GetByIdAsync ---

    [Test]
    public async Task GetByIdAsync_ExistingFolder_ReturnsIt()
    {
        var folder = await AddAsync("Vežbe", 0);

        var result = await _repository.GetByIdAsync(folder.Id);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value, Is.SameAs(folder));
    }

    [Test]
    public async Task GetByIdAsync_UnknownFolder_ReturnsNotFoundWithEmptyFallback()
    {
        var result = await _repository.GetByIdAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
        });
    }

    [Test]
    public async Task GetByIdAsync_CancelledRequest_ReturnsCancelled()
    {
        var folder = await AddAsync("Vežbe", 0);

        var result = await _repository.GetByIdAsync(folder.Id, new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
    }

    // --- RenameAsync ---

    [Test]
    public async Task RenameAsync_ChangesNameAndKeepsPlaceAndIdentity()
    {
        var parent = await AddAsync("Predavanja", 0);
        var folder = await AddAsync("Vežbe", 4, parentId: parent.Id);

        var result = await _repository.RenameAsync(folder.Id, "  Laboratorija ");

        Assert.That(result.IsSuccess, Is.True);
        var stored = (await _repository.GetByIdAsync(folder.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(stored, Is.SameAs(result.Value));
            Assert.That(stored.Name, Is.EqualTo("Laboratorija"));
            Assert.That(stored.Id, Is.EqualTo(folder.Id));
            Assert.That(stored.ParentFolderId, Is.EqualTo(parent.Id));
            Assert.That(stored.SortOrder, Is.EqualTo(4));
            Assert.That(stored.CourseOfferingId, Is.EqualTo(OfferingId));
        });
    }

    // Veza podfascikle ka nadređenoj ide preko identifikatora, pa preimenovanje roditelja ne sme da je prekine.
    [Test]
    public async Task RenameAsync_KeepsChildrenAttachedToRenamedFolder()
    {
        var parent = await AddAsync("Vežbe", 0);
        var child = await AddAsync("Vežba 1", 0, parentId: parent.Id);

        await _repository.RenameAsync(parent.Id, "Laboratorija");

        var children = (await _repository.ListByParentAsync(OfferingId, parent.Id)).Value;
        Assert.That(children, Is.EqualTo(new[] { child }));
    }

    [Test]
    public async Task RenameAsync_DoesNotChangeOtherFolders()
    {
        var first = await AddAsync("Predavanja", 0);
        var second = await AddAsync("Vežbe", 1);

        await _repository.RenameAsync(second.Id, "Ispiti");

        var all = (await _repository.ListByOfferingAsync(OfferingId)).Value;
        Assert.That(all.Select(f => (f.Name, f.SortOrder)).OrderBy(f => f.SortOrder),
            Is.EqualTo(new[] { ("Predavanja", 0), ("Ispiti", 1) }));
        Assert.That(all, Does.Contain(first));
    }

    [TestCase("Predavanja")]
    [TestCase("  predavanja ")]
    public async Task RenameAsync_NameTakenOnSameLevel_ReturnsConflictAndChangesNothing(string name)
    {
        await AddAsync("Predavanja", 0);
        var folder = await AddAsync("Vežbe", 1);

        var result = await _repository.RenameAsync(folder.Id, name);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("fascikla.naziv_zauzet"));
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
            Assert.That((await _repository.GetByIdAsync(folder.Id)).Value.Name, Is.EqualTo("Vežbe"));
        });
    }

    // Granični slučaj: ista fascikla se ne sukobljava sa samom sobom.
    [TestCase("Vežbe")]
    [TestCase("vežbe")]
    [TestCase("  VEŽBE  ")]
    public async Task RenameAsync_SameNameOrOnlyCaseChange_Succeeds(string name)
    {
        var folder = await AddAsync("Vežbe", 0);

        var result = await _repository.RenameAsync(folder.Id, name);

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.Name, Is.EqualTo(name.Trim()));
    }

    [Test]
    public async Task RenameAsync_NameUsedOnAnotherLevel_Succeeds()
    {
        var parent = await AddAsync("Predavanja", 0);
        await AddAsync("Vežbe", 0, parentId: parent.Id);
        var rootFolder = await AddAsync("Ispiti", 1);

        var result = await _repository.RenameAsync(rootFolder.Id, "Vežbe");

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task RenameAsync_NameUsedOnAnotherOffering_Succeeds()
    {
        await AddAsync("Vežbe", 0, offeringId: Guid.NewGuid());
        var folder = await AddAsync("Ispiti", 0);

        var result = await _repository.RenameAsync(folder.Id, "Vežbe");

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task RenameAsync_UnknownFolder_ReturnsNotFound()
    {
        var result = await _repository.RenameAsync(Guid.NewGuid(), "Vežbe");

        Assert.That(result.Error.Code, Is.EqualTo("fascikla.nije_pronadjena"));
    }

    [Test]
    public async Task RenameAsync_CancelledRequest_ChangesNothing()
    {
        var folder = await AddAsync("Vežbe", 0);

        var result = await _repository.RenameAsync(folder.Id, "Ispiti", new CancellationToken(canceled: true));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        Assert.That((await _repository.GetByIdAsync(folder.Id)).Value.Name, Is.EqualTo("Vežbe"));
    }

    // Provera i izmena su nedeljive: od dva istovremena preimenovanja u isti naziv prolazi tačno jedno.
    [Test]
    public async Task RenameAsync_TwoConcurrentRenamesToSameName_OnlyOneSucceeds()
    {
        var first = await AddAsync("A", 0);
        var second = await AddAsync("B", 1);

        var results = await Task.WhenAll(
            Task.Run(() => _repository.RenameAsync(first.Id, "Ispiti")),
            Task.Run(() => _repository.RenameAsync(second.Id, "Ispiti")));

        Assert.That(results.Count(r => r.IsSuccess), Is.EqualTo(1));
        Assert.That(results.Single(r => r.IsFailure).Error.Code, Is.EqualTo("fascikla.naziv_zauzet"));
        var names = (await _repository.ListByOfferingAsync(OfferingId)).Value.Select(f => f.Name);
        Assert.That(names.Count(n => n == "Ispiti"), Is.EqualTo(1));
    }
}
