using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-010, US-06: posle premeštanja materijal ostaje isti — prilozi, spoljne veze i stanje objave
/// se ne menjaju. Prilozi i veze su vezani za identifikator materijala, koji premeštanje ne menja
/// (poslovno pravilo ST-010), pa ih <see cref="MoveMaterialToFolderHandler"/> i ne dira.
/// </summary>
[TestFixture]
public sealed class MoveMaterialKeepsMaterialUnchangedTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialFolderRepository _folders = null!;
    private InMemoryMaterialAttachmentRepository _attachments = null!;
    private InMemoryMaterialExternalLinkRepository _links = null!;
    private MoveMaterialToFolderHandler _handler = null!;
    private MaterialFolder _from = null!;
    private MaterialFolder _to = null!;

    [SetUp]
    public async Task SetUp()
    {
        var store = new InMemoryMaterialStore();
        _materials = new InMemoryMaterialRepository(store);
        _folders = new InMemoryMaterialFolderRepository(store);
        _attachments = new InMemoryMaterialAttachmentRepository();
        _links = new InMemoryMaterialExternalLinkRepository();
        _handler = new MoveMaterialToFolderHandler(
            _materials,
            new InMemoryOfferingStaffChecker([(TeacherId, OfferingId)]));

        _from = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Predavanja", 0);
        _to = new MaterialFolder(Guid.NewGuid(), OfferingId, MaterialFolder.RootId, "Vežbe", 1);
        await _folders.AddAsync(_from);
        await _folders.AddAsync(_to);
    }

    private async Task<Material> AddMaterialAsync()
    {
        var material = new Material(Guid.NewGuid(), OfferingId, "Vežbe 1", "Zadaci za vežbu", _from.Id);
        Assert.That((await _materials.AddAsync(material)).IsSuccess, Is.True);
        return material;
    }

    private async Task<MaterialAttachment> AddAttachmentAsync(Material material, string fileName)
    {
        var attachment = new MaterialAttachment(
            Guid.NewGuid(), material.Id, fileName, "application/pdf", 1024, Guid.NewGuid().ToString("N"));
        Assert.That((await _attachments.AddAsync(attachment)).IsSuccess, Is.True);
        return attachment;
    }

    private async Task<MaterialExternalLink> AddLinkAsync(Material material, string url)
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), material.Id, url);
        Assert.That((await _links.AddAsync(link)).IsSuccess, Is.True);
        return link;
    }

    private async Task MoveAsync(Material material, Guid targetFolderId)
    {
        var result = await _handler.HandleAsync(new MoveMaterialToFolderCommand(TeacherId, material.Id, targetFolderId));
        Assert.That(result.IsSuccess, Is.True);
    }

    private async Task<Material> SavedAsync(Material material) =>
        (await _materials.GetByIdAsync(material.Id)).Value;

    // --- Prilozi i spoljne veze ---

    [Test]
    public async Task Move_KeepsAllAttachmentsWithSameData()
    {
        var material = await AddMaterialAsync();
        var pdf = await AddAttachmentAsync(material, "skripta.pdf");
        var zip = await AddAttachmentAsync(material, "primeri.zip");

        await MoveAsync(material, _to.Id);

        var attachments = await _attachments.ListByMaterialAsync(material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(attachments.Select(a => a.Id), Is.EquivalentTo(new[] { pdf.Id, zip.Id }));
            Assert.That(attachments.Select(a => a.OriginalFileName), Is.EquivalentTo(new[] { "skripta.pdf", "primeri.zip" }));
            Assert.That(attachments.Select(a => a.StorageKey), Is.EquivalentTo(new[] { pdf.StorageKey, zip.StorageKey }));
        });
    }

    [Test]
    public async Task Move_KeepsAllExternalLinks()
    {
        var material = await AddMaterialAsync();
        var video = await AddLinkAsync(material, "https://video.example.org/vezbe-1");
        var docs = await AddLinkAsync(material, "https://docs.example.org/vezbe-1");

        await MoveAsync(material, _to.Id);

        var links = await _links.ListByMaterialAsync(material.Id);
        Assert.Multiple(() =>
        {
            Assert.That(links.Select(l => l.Id), Is.EquivalentTo(new[] { video.Id, docs.Id }));
            Assert.That(links.Select(l => l.Url), Is.EquivalentTo(new[] { video.Url, docs.Url }));
        });
    }

    // Granični slučaj: materijal bez priloga i veza ih ni posle premeštanja nema.
    [Test]
    public async Task Move_MaterialWithoutSources_StillHasNone()
    {
        var material = await AddMaterialAsync();

        await MoveAsync(material, _to.Id);

        Assert.Multiple(async () =>
        {
            Assert.That(await _attachments.ListByMaterialAsync(material.Id), Is.Empty);
            Assert.That(await _links.ListByMaterialAsync(material.Id), Is.Empty);
        });
    }

    // Prilozi i veze ostaju i kad materijal ide u koren, i kad se premešta više puta zaredom.
    [Test]
    public async Task Move_ToRootAndBack_KeepsAttachmentsAndLinks()
    {
        var material = await AddMaterialAsync();
        var attachment = await AddAttachmentAsync(material, "skripta.pdf");
        var link = await AddLinkAsync(material, "https://video.example.org/vezbe-1");

        await MoveAsync(material, targetFolderId: MaterialFolder.RootId);
        await MoveAsync(material, _to.Id);

        Assert.Multiple(async () =>
        {
            Assert.That((await _attachments.ListByMaterialAsync(material.Id)).Select(a => a.Id), Is.EqualTo(new[] { attachment.Id }));
            Assert.That((await _links.ListByMaterialAsync(material.Id)).Select(l => l.Id), Is.EqualTo(new[] { link.Id }));
            Assert.That((await SavedAsync(material)).FolderId, Is.EqualTo(_to.Id));
        });
    }

    // Prilozi drugog materijala se ne mešaju sa premeštenim materijalom.
    [Test]
    public async Task Move_DoesNotTouchSourcesOfOtherMaterial()
    {
        var moved = await AddMaterialAsync();
        var other = await AddMaterialAsync();
        var otherAttachment = await AddAttachmentAsync(other, "drugi.pdf");

        await MoveAsync(moved, _to.Id);

        Assert.Multiple(async () =>
        {
            Assert.That(await _attachments.ListByMaterialAsync(moved.Id), Is.Empty);
            Assert.That((await _attachments.ListByMaterialAsync(other.Id)).Select(a => a.Id), Is.EqualTo(new[] { otherAttachment.Id }));
            Assert.That((await SavedAsync(other)).FolderId, Is.EqualTo(_from.Id));
        });
    }

    // --- Stanje objave i ostali podaci ---

    [Test]
    public async Task Move_DraftStaysDraft()
    {
        var material = await AddMaterialAsync();

        await MoveAsync(material, _to.Id);

        Assert.That((await SavedAsync(material)).PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task Move_PublishedStaysPublished()
    {
        var material = await AddMaterialAsync();
        material.Publish();
        await _materials.UpdateAsync(material);

        await MoveAsync(material, _to.Id);

        Assert.That((await SavedAsync(material)).PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    [Test]
    public async Task Move_WithdrawnStaysWithdrawn()
    {
        var material = await AddMaterialAsync();
        material.Publish();
        material.Withdraw();
        await _materials.UpdateAsync(material);

        await MoveAsync(material, targetFolderId: MaterialFolder.RootId);

        Assert.That((await SavedAsync(material)).PublicationState, Is.EqualTo(MaterialPublicationState.Withdrawn));
    }

    [Test]
    public async Task Move_KeepsIdentityNameDescriptionAndOffering()
    {
        var material = await AddMaterialAsync();

        await MoveAsync(material, _to.Id);

        var saved = await SavedAsync(material);
        Assert.Multiple(() =>
        {
            Assert.That(saved.Id, Is.EqualTo(material.Id));
            Assert.That(saved.CourseOfferingId, Is.EqualTo(OfferingId));
            Assert.That(saved.Name, Is.EqualTo("Vežbe 1"));
            Assert.That(saved.Description, Is.EqualTo("Zadaci za vežbu"));
            Assert.That(saved.LastModifiedAt, Is.Null);
        });
    }
}
