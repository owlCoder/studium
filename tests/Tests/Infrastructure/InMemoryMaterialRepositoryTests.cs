using NUnit.Framework;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;

namespace Tests.Infrastructure;

/// <summary>
/// Memorijski repozitorijum materijala (ST-009): greške se vraćaju kao MaterialResult (ADR-0005).
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialRepositoryTests
{
    // --- Dodavanje ---

    [Test]
    public async Task AddAsync_ThenGetByIdAsync_ReturnsDraftWithSameData()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", "Opis");

        var added = await repository.AddAsync(material);
        var loaded = (await repository.GetByIdAsync(material.Id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(added.IsSuccess, Is.True);
            Assert.That(loaded.Id, Is.EqualTo(material.Id));
            Assert.That(loaded.CourseOfferingId, Is.EqualTo(material.CourseOfferingId));
            Assert.That(loaded.Name, Is.EqualTo("Predavanje 1"));
            Assert.That(loaded.Description, Is.EqualTo("Opis"));
            Assert.That(loaded.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        });
    }

    [Test]
    public async Task AddAsync_DuplicateId_ReturnsDuplicateErrorAndKeepsOriginal()
    {
        var repository = new InMemoryMaterialRepository();
        var id = Guid.NewGuid();
        var original = new Material(id, Guid.NewGuid(), "Original", string.Empty);
        var duplicate = new Material(id, Guid.NewGuid(), "Duplikat", string.Empty);
        await repository.AddAsync(original);

        var result = await repository.AddAsync(duplicate);
        var stored = (await repository.GetByIdAsync(id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.duplikat"));
            Assert.That(result.Error.Message, Is.EqualTo($"Materijal sa identifikatorom '{id}' već postoji."));
            Assert.That(stored.Name, Is.EqualTo("Original"));
        });
    }

    [Test]
    public async Task AddAsync_CancelledRequest_ReturnsCancelledAndSavesNothing()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);

        var result = await repository.AddAsync(material, new CancellationToken(canceled: true));
        var stored = await repository.GetByIdAsync(material.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(stored.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
        });
    }

    // --- Čitanje ---

    [Test]
    public async Task GetByIdAsync_UnknownId_ReturnsNotFoundWithEmptyMaterial()
    {
        var repository = new InMemoryMaterialRepository();

        var loaded = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(loaded.IsFailure, Is.True);
            Assert.That(loaded.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
            Assert.That(loaded.Error.Message, Is.EqualTo("Materijal ne postoji."));
            Assert.That(loaded.Value.Id, Is.EqualTo(Guid.Empty));
        });
    }

    [Test]
    public async Task GetByIdAsync_CancelledRequest_ReturnsCancelledEvenForExistingMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);
        await repository.AddAsync(material);

        var loaded = await repository.GetByIdAsync(material.Id, new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(loaded.IsFailure, Is.True);
            Assert.That(loaded.Error.Code, Is.EqualTo("zahtev.otkazan"));
        });
    }

    // --- Skladište čuva i vraća kopije: izmena važi tek posle UpdateAsync ---

    [Test]
    public async Task AddAsync_LaterChangeOfAddedMaterial_DoesNotChangeStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);
        await repository.AddAsync(material);

        material.Publish();

        var stored = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task GetByIdAsync_ChangeOfLoadedMaterial_DoesNotChangeStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var id = Guid.NewGuid();
        await repository.AddAsync(new Material(id, Guid.NewGuid(), "Naziv", string.Empty));

        (await repository.GetByIdAsync(id)).Value.Publish();

        var stored = (await repository.GetByIdAsync(id)).Value;
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task ListByOfferingAsync_ChangeOfListedMaterial_DoesNotChangeStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var offeringId = Guid.NewGuid();
        await repository.AddAsync(new Material(Guid.NewGuid(), offeringId, "Naziv", string.Empty));

        (await repository.ListByOfferingAsync(offeringId)).Value.Single().Publish();

        var stored = (await repository.ListByOfferingAsync(offeringId)).Value.Single();
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task UpdateAsync_LaterChangeOfSavedMaterial_DoesNotChangeStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);
        await repository.AddAsync(material);
        material.Publish();
        await repository.UpdateAsync(material);

        material.Withdraw();

        var stored = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    // --- Istovremene izmene: zastarela kopija se odbija, da ne poništi tuđu izmenu ---

    private static async Task<(InMemoryMaterialRepository Repository, MaterialFolder Folder)> RepositoryWithFolderAsync()
    {
        var store = new InMemoryMaterialStore();
        var folder = new MaterialFolder(Guid.NewGuid(), Guid.NewGuid(), MaterialFolder.RootId, "Vežbe", 0);
        Assert.That((await new InMemoryMaterialFolderRepository(store).AddAsync(folder)).IsSuccess, Is.True);
        return (new InMemoryMaterialRepository(store), folder);
    }

    [Test]
    public async Task UpdateAsync_MaterialWithdrawnAfterLoading_RejectsStaleCopyAndStaysWithdrawn()
    {
        var (repository, folder) = await RepositoryWithFolderAsync();
        var folderId = folder.Id;
        var material = new Material(Guid.NewGuid(), folder.CourseOfferingId, "Naziv", string.Empty, folderId);
        material.Publish();
        await repository.AddAsync(material);
        var loadedByA = (await repository.GetByIdAsync(material.Id)).Value;
        var loadedByB = (await repository.GetByIdAsync(material.Id)).Value;

        loadedByB.Withdraw();
        var savedByB = await repository.UpdateAsync(loadedByB);
        loadedByA.MoveToFolder(MaterialFolder.RootId, sortOrder: 0);
        var savedByA = await repository.UpdateAsync(loadedByA);

        var stored = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(savedByB.IsSuccess, Is.True);
            Assert.That(savedByA.IsFailure, Is.True);
            Assert.That(savedByA.Error.Code, Is.EqualTo("materijal.zastarela_verzija"));
            Assert.That(savedByA.Error.Message,
                Is.EqualTo("Materijal je u međuvremenu izmenjen. Učitajte ga ponovo, pa ponovite izmenu."));
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            Assert.That(stored.FolderId, Is.EqualTo(folderId));
        });
    }

    [Test]
    public async Task UpdateAsync_AfterRejection_ReloadedMaterialIsSavedWithBothChanges()
    {
        var (repository, folder) = await RepositoryWithFolderAsync();
        var material = new Material(Guid.NewGuid(), folder.CourseOfferingId, "Naziv", string.Empty, folder.Id);
        material.Publish();
        await repository.AddAsync(material);
        var stale = (await repository.GetByIdAsync(material.Id)).Value;
        var withdrawn = (await repository.GetByIdAsync(material.Id)).Value;
        withdrawn.Withdraw();
        await repository.UpdateAsync(withdrawn);
        await repository.UpdateAsync(stale);

        var reloaded = (await repository.GetByIdAsync(material.Id)).Value;
        reloaded.MoveToFolder(MaterialFolder.RootId, sortOrder: 0);
        var result = await repository.UpdateAsync(reloaded);

        var stored = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
            Assert.That(stored.FolderId, Is.EqualTo(MaterialFolder.RootId));
        });
    }

    // Granični slučaj: i sopstvena kopija je zastarela posle uspešnog čuvanja.
    [Test]
    public async Task UpdateAsync_SameCopySavedTwice_SecondSaveIsRejected()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);
        await repository.AddAsync(material);

        var first = await repository.UpdateAsync(material);
        var second = await repository.UpdateAsync(material);

        var stored = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(first.IsSuccess, Is.True);
            Assert.That(second.Error.Code, Is.EqualTo("materijal.zastarela_verzija"));
            Assert.That(stored.Version, Is.EqualTo(1));
        });
    }

    // Svaku verziju zamenjuje tačno jedno uspešno čuvanje, pa je broj uspeha jednak broju verzije.
    // Ostala čuvanja se prijavljuju kao zastarela kopija, a ne kao nepostojeći materijal.
    [Test]
    public async Task UpdateAsync_ConcurrentUpdatesOfSameMaterial_NoSavedChangeIsLost()
    {
        var repository = new InMemoryMaterialRepository();
        var id = Guid.NewGuid();
        await repository.AddAsync(new Material(id, Guid.NewGuid(), "Naziv", string.Empty));

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
        {
            var saved = new List<MaterialResult<Unit>>();
            for (var i = 0; i < 2000; i++)
                saved.Add(await repository.UpdateAsync((await repository.GetByIdAsync(id)).Value));
            return saved;
        })));

        var all = results.SelectMany(r => r).ToArray();
        var stored = (await repository.GetByIdAsync(id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(stored.Version, Is.EqualTo(all.Count(r => r.IsSuccess)));
            Assert.That(all.Where(r => r.IsFailure).Select(r => r.Error.Code).Distinct(),
                Is.All.EqualTo("materijal.zastarela_verzija"));
        });
    }

    // --- ST-009, US-02: čuvanje izmena ---

    [Test]
    public async Task UpdateAsync_StoresChangesOfExistingMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Staro", string.Empty);
        await repository.AddAsync(material);

        material.UpdateDetails("Novo", "Novi opis", DateTimeOffset.UtcNow);
        var result = await repository.UpdateAsync(material);
        var loaded = (await repository.GetByIdAsync(material.Id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(loaded.Name, Is.EqualTo("Novo"));
        });
    }

    [Test]
    public async Task UpdateAsync_UnknownMaterial_ReturnsNotFoundAndDoesNotAddIt()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", string.Empty);

        var result = await repository.UpdateAsync(material);
        var stored = await repository.GetByIdAsync(material.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
            Assert.That(result.Error.Message, Is.EqualTo($"Materijal sa identifikatorom '{material.Id}' ne postoji."));
            Assert.That(stored.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
        });
    }

    [Test]
    public async Task UpdateAsync_CancelledRequest_ReturnsCancelledAndKeepsStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var id = Guid.NewGuid();
        await repository.AddAsync(new Material(id, Guid.NewGuid(), "Staro", string.Empty));
        var changed = new Material(id, Guid.NewGuid(), "Novo", string.Empty);

        var result = await repository.UpdateAsync(changed, new CancellationToken(canceled: true));
        var stored = (await repository.GetByIdAsync(id)).Value;

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(stored.Name, Is.EqualTo("Staro"));
        });
    }
}
