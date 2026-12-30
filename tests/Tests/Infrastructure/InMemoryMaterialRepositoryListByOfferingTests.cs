using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

/// <summary>
/// ST-009, US-10: čitanje materijala jednog izvođenja iz memorijskog skladišta.
/// </summary>
[TestFixture]
public sealed class InMemoryMaterialRepositoryListByOfferingTests
{
    // Pozitivno ponašanje

    [Test]
    public async Task ListByOfferingAsync_ReturnsOnlyMaterialsOfThatOffering()
    {
        var repository = new InMemoryMaterialRepository();
        var offeringId = Guid.NewGuid();
        var first = new Material(Guid.NewGuid(), offeringId, "Predavanje 1", string.Empty);
        var second = new Material(Guid.NewGuid(), offeringId, "Predavanje 2", string.Empty);
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await repository.AddAsync(new Material(Guid.NewGuid(), Guid.NewGuid(), "Tuđi predmet", string.Empty));

        var result = (await repository.ListByOfferingAsync(offeringId)).Value;

        Assert.That(result.Select(m => m.Id), Is.EquivalentTo(new[] { first.Id, second.Id }));
    }

    [Test]
    public async Task ListByOfferingAsync_ReturnsMaterialsInAllPublicationStates()
    {
        var repository = new InMemoryMaterialRepository();
        var offeringId = Guid.NewGuid();
        var draft = new Material(Guid.NewGuid(), offeringId, "Nacrt", string.Empty);
        var published = new Material(Guid.NewGuid(), offeringId, "Objavljen", string.Empty);
        published.Publish();
        await repository.AddAsync(draft);
        await repository.AddAsync(published);

        var result = (await repository.ListByOfferingAsync(offeringId)).Value;

        Assert.That(result.Select(m => m.Id), Is.EquivalentTo(new[] { draft.Id, published.Id }));
    }

    // Negativno ponašanje

    [Test]
    public async Task ListByOfferingAsync_CanceledToken_ReturnsCancelledWithEmptyList()
    {
        var repository = new InMemoryMaterialRepository();
        await repository.AddAsync(new Material(Guid.NewGuid(), Guid.NewGuid(), "A", string.Empty));

        var result = await repository.ListByOfferingAsync(Guid.NewGuid(), new CancellationToken(canceled: true));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(result.Value, Is.Empty);
        });
    }

    // Granično ponašanje

    [Test]
    public async Task ListByOfferingAsync_EmptyRepositoryReturnsEmptyList()
    {
        var repository = new InMemoryMaterialRepository();

        Assert.That((await repository.ListByOfferingAsync(Guid.NewGuid())).Value, Is.Empty);
    }

    [Test]
    public async Task ListByOfferingAsync_OfferingWithoutMaterialsReturnsEmptyList()
    {
        var repository = new InMemoryMaterialRepository();
        await repository.AddAsync(new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje", string.Empty));

        Assert.That((await repository.ListByOfferingAsync(Guid.NewGuid())).Value, Is.Empty);
    }

    [Test]
    public async Task ListByOfferingAsync_EmptyOfferingIdReturnsEmptyList()
    {
        var repository = new InMemoryMaterialRepository();
        await repository.AddAsync(new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje", string.Empty));

        Assert.That((await repository.ListByOfferingAsync(Guid.Empty)).Value, Is.Empty);
    }
}
