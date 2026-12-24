using NUnit.Framework;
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
        var original = new Material(id, Guid.NewGuid(), "Original", null);
        var duplicate = new Material(id, Guid.NewGuid(), "Duplikat", null);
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
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", null);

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
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", null);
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
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", null);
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
        await repository.AddAsync(new Material(id, Guid.NewGuid(), "Naziv", null));

        (await repository.GetByIdAsync(id)).Value.Publish();

        var stored = (await repository.GetByIdAsync(id)).Value;
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task ListByOfferingAsync_ChangeOfListedMaterial_DoesNotChangeStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var offeringId = Guid.NewGuid();
        await repository.AddAsync(new Material(Guid.NewGuid(), offeringId, "Naziv", null));

        (await repository.ListByOfferingAsync(offeringId)).Value.Single().Publish();

        var stored = (await repository.ListByOfferingAsync(offeringId)).Value.Single();
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task UpdateAsync_LaterChangeOfSavedMaterial_DoesNotChangeStoredMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", null);
        await repository.AddAsync(material);
        material.Publish();
        await repository.UpdateAsync(material);

        material.Withdraw();

        var stored = (await repository.GetByIdAsync(material.Id)).Value;
        Assert.That(stored.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    // Istovremeno čuvanje istog materijala ne sme da se prijavi kao nepostojeći materijal.
    [Test]
    public async Task UpdateAsync_ConcurrentUpdatesOfSameMaterial_AllSucceed()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", null);
        await repository.AddAsync(material);

        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(async () =>
        {
            var allSucceeded = true;
            for (var i = 0; i < 2000; i++)
                allSucceeded &= (await repository.UpdateAsync(material)).IsSuccess;
            return allSucceeded;
        })));

        Assert.That(results, Is.All.True);
    }

    // --- ST-009, US-02: čuvanje izmena ---

    [Test]
    public async Task UpdateAsync_StoresChangesOfExistingMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Staro", null);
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
        var material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Naziv", null);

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
        await repository.AddAsync(new Material(id, Guid.NewGuid(), "Staro", null));
        var changed = new Material(id, Guid.NewGuid(), "Novo", null);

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
