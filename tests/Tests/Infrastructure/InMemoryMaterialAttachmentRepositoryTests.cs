using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Infrastructure;

[TestFixture]
public sealed class InMemoryMaterialAttachmentRepositoryTests
{
    private static MaterialAttachment CreateAttachment(Guid materialId, string name = "a.pdf") =>
        new(Guid.NewGuid(), materialId, name, "application/pdf", 100, Guid.NewGuid().ToString("N"));

    // Pozitivno ponašanje

    [Test]
    public async Task AddAsync_ThenListByMaterial_ReturnsAttachmentWithMetadata()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var materialId = Guid.NewGuid();
        var attachment = CreateAttachment(materialId, "Predavanje 1.pdf");

        var added = await repository.AddAsync(attachment);
        var result = await repository.ListByMaterialAsync(materialId);

        Assert.That(added.IsSuccess, Is.True);
        Assert.That(result, Has.Count.EqualTo(1));

        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].OriginalFileName, Is.EqualTo("Predavanje 1.pdf"));
        Assert.That(result[0].ContentType, Is.EqualTo("application/pdf"));
        Assert.That(result[0].SizeInBytes, Is.EqualTo(100));
    }

    [Test]
    public async Task ListByMaterial_ReturnsOnlyAttachmentsOfThatMaterial()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var materialId = Guid.NewGuid();
        var otherMaterialId = Guid.NewGuid();
        var first = CreateAttachment(materialId, "1.pdf");
        var second = CreateAttachment(materialId, "2.pdf");
        await repository.AddAsync(first);
        await repository.AddAsync(second);
        await repository.AddAsync(CreateAttachment(otherMaterialId, "tudji.pdf"));

        var result = await repository.ListByMaterialAsync(materialId);

        Assert.That(result.Select(a => a.Id), Is.EquivalentTo(new[] { first.Id, second.Id }));
    }

    [Test]
    public async Task AddAsync_SameOriginalNameTwice_StoresBothAttachments()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var materialId = Guid.NewGuid();
        await repository.AddAsync(CreateAttachment(materialId, "isti.pdf"));
        await repository.AddAsync(CreateAttachment(materialId, "isti.pdf"));

        var result = await repository.ListByMaterialAsync(materialId);

        Assert.That(result, Has.Count.EqualTo(2));
    }

    // Granično ponašanje

    [Test]
    public async Task ListByMaterial_WithoutAttachments_ReturnsEmptyList()
    {
        var repository = new InMemoryMaterialAttachmentRepository();

        var result = await repository.ListByMaterialAsync(Guid.NewGuid());

        Assert.That(result, Is.Empty);
    }

    // Negativno ponašanje

    [Test]
    public async Task AddAsync_DuplicateId_ReturnsFailureAndKeepsOriginal()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var materialId = Guid.NewGuid();
        var original = CreateAttachment(materialId, "original.pdf");
        await repository.AddAsync(original);
        var duplicate = new MaterialAttachment(
            original.Id, materialId, "duplikat.pdf", "application/pdf", 1, Guid.NewGuid().ToString("N"));

        var added = await repository.AddAsync(duplicate);

        var stored = await repository.ListByMaterialAsync(materialId);

        Assert.Multiple(() =>
        {
            Assert.That(added.IsFailure, Is.True);
            Assert.That(added.Error.Code, Is.EqualTo("prilog.duplikat"));
            Assert.That(added.Error.Message, Does.Contain(original.Id.ToString()));
            Assert.That(stored, Has.Count.EqualTo(1));
            Assert.That(stored[0].OriginalFileName, Is.EqualTo("original.pdf"));
        });
    }

    [Test]
    public async Task AddAsync_WhenCancelled_ReturnsFailureAndStoresNothing()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var materialId = Guid.NewGuid();
        using var source = new CancellationTokenSource();
        source.Cancel();

        var added = await repository.AddAsync(CreateAttachment(materialId), source.Token);
        var stored = await repository.ListByMaterialAsync(materialId);

        Assert.Multiple(() =>
        {
            Assert.That(added.IsFailure, Is.True);
            Assert.That(added.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(stored, Is.Empty);
        });
    }

    // US-07: čitanje i uklanjanje jednog priloga

    [Test]
    public async Task GetByIdAsync_ReturnsSavedAttachment()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var attachment = CreateAttachment(Guid.NewGuid(), "a.pdf");
        await repository.AddAsync(attachment);

        var found = await repository.GetByIdAsync(attachment.Id);

        Assert.Multiple(() =>
        {
            Assert.That(found.IsSuccess, Is.True);
            Assert.That(found.Value, Is.SameAs(attachment));
        });
    }

    [Test]
    public async Task GetByIdAsync_Unknown_ReturnsNotFound()
    {
        var repository = new InMemoryMaterialAttachmentRepository();

        var found = await repository.GetByIdAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(found.IsFailure, Is.True);
            Assert.That(found.Error.Code, Is.EqualTo("prilog.nije_pronadjen"));
            Assert.That(found.Value, Is.Not.Null);
        });
    }

    [Test]
    public async Task GetByIdAsync_WhenCancelled_ReturnsCancelled()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var attachment = CreateAttachment(Guid.NewGuid());
        await repository.AddAsync(attachment);
        using var source = new CancellationTokenSource();
        source.Cancel();

        var found = await repository.GetByIdAsync(attachment.Id, source.Token);

        Assert.Multiple(() =>
        {
            Assert.That(found.IsFailure, Is.True);
            Assert.That(found.Error.Code, Is.EqualTo("zahtev.otkazan"));
        });
    }

    [Test]
    public async Task RemoveAsync_RemovesOnlyThatAttachment()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var materialId = Guid.NewGuid();
        var removed = CreateAttachment(materialId, "staro.pdf");
        var kept = CreateAttachment(materialId, "aktuelno.pdf");
        await repository.AddAsync(removed);
        await repository.AddAsync(kept);

        var result = await repository.RemoveAsync(removed.Id);
        var left = await repository.ListByMaterialAsync(materialId);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(left.Select(a => a.Id), Is.EqualTo(new[] { kept.Id }));
        });
    }

    [Test]
    public async Task RemoveAsync_UnknownOrAlreadyRemoved_ReturnsNotFound()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var attachment = CreateAttachment(Guid.NewGuid());
        await repository.AddAsync(attachment);
        await repository.RemoveAsync(attachment.Id);

        var again = await repository.RemoveAsync(attachment.Id);
        var unknown = await repository.RemoveAsync(Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(again.IsFailure, Is.True);
            Assert.That(again.Error.Code, Is.EqualTo("prilog.nije_pronadjen"));
            Assert.That(unknown.IsFailure, Is.True);
            Assert.That(unknown.Error.Code, Is.EqualTo("prilog.nije_pronadjen"));
        });
    }

    [Test]
    public async Task RemoveAsync_WhenCancelled_ReturnsFailureAndKeepsAttachment()
    {
        var repository = new InMemoryMaterialAttachmentRepository();
        var attachment = CreateAttachment(Guid.NewGuid());
        await repository.AddAsync(attachment);
        using var source = new CancellationTokenSource();
        source.Cancel();

        var removed = await repository.RemoveAsync(attachment.Id, source.Token);
        var stillThere = await repository.GetByIdAsync(attachment.Id);

        Assert.Multiple(() =>
        {
            Assert.That(removed.IsFailure, Is.True);
            Assert.That(removed.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(stillThere.IsSuccess, Is.True);
        });
    }
}
