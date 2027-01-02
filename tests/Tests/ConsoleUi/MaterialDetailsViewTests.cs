using Application.Materials;
using ConsoleUi.Materials;
using Domain.Materials;
using Infrastructure.Access;
using Infrastructure.Materials;
using NUnit.Framework;

namespace Tests.ConsoleUi;

/// <summary>
/// ST-009, US-11 (stavka 1): konzolni prikaz strane detalja materijala.
/// </summary>
[TestFixture]
public sealed class MaterialDetailsViewTests
{
    private static readonly Guid Offering = Guid.NewGuid();
    private static readonly Guid Student = Guid.NewGuid();
    private static readonly Guid Outsider = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialExternalLinkRepository _links = null!;
    private InMemoryMaterialAttachmentRepository _attachments = null!;

    [SetUp]
    public void SetUp()
    {
        _materials = new InMemoryMaterialRepository();
        _links = new InMemoryMaterialExternalLinkRepository();
        _attachments = new InMemoryMaterialAttachmentRepository();
    }

    private async Task<(MaterialResult<MaterialDetails> Result, string Output)> ShowAsync(
        Guid userId,
        Guid materialId,
        CancellationToken cancellationToken = default)
    {
        var memberships = new InMemoryMembershipReader(new[]
        {
            new OfferingMembership(Student, Offering, MembershipKind.Student, IsActive: true),
        });
        var output = new StringWriter();
        var view = new MaterialDetailsView(
            new GetMaterialDetailsHandler(_materials, _links, _attachments, memberships), output);

        var result = await view.ShowAsync(userId, materialId, cancellationToken);
        return (result, output.ToString());
    }

    private async Task<Material> AddPublishedMaterialAsync(string description)
    {
        var material = new Material(Guid.NewGuid(), Offering, "Vežbe 1", description);
        material.Publish();
        await _materials.AddAsync(material);
        return material;
    }

    [Test]
    public async Task ShowAsync_PrintsNameDescriptionLinksAndAttachments()
    {
        var material = await AddPublishedMaterialAsync("Uvod u predmet");
        await _links.AddAsync(new MaterialExternalLink(Guid.NewGuid(), material.Id, "https://example.org/video"));
        await _attachments.AddAsync(new MaterialAttachment(
            Guid.NewGuid(), material.Id, "vezbe-1.zip", "application/zip", 3 * 1024 * 1024 / 2, Guid.NewGuid().ToString("N")));
        await _attachments.AddAsync(new MaterialAttachment(
            Guid.NewGuid(), material.Id, "skripta.pdf", "application/pdf", 2048, Guid.NewGuid().ToString("N")));

        var (result, output) = await ShowAsync(Student, material.Id);

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        Assert.That(result.Value.Id, Is.EqualTo(material.Id));
        Assert.That(output, Is.EqualTo(string.Join(Environment.NewLine,
            "Vežbe 1",
            "Opis: Uvod u predmet",
            "",
            "Spoljne veze (1):",
            "  - https://example.org/video",
            "Prilozi (2):",
            "  - skripta.pdf (application/pdf, 2 KB)",
            "  - vezbe-1.zip (application/zip, 1.5 MB)",
            "")));
    }

    // US-11, stavka 2: prikaz izvornog naziva, tipa i veličine priloga.

    [TestCase(0L, "0 B")]
    [TestCase(7L, "7 B")]
    [TestCase(20L * 1024 * 1024, "20 MB")]
    public async Task ShowAsync_AttachmentShowsOriginalNameTypeAndSize(long size, string expectedSize)
    {
        var material = await AddPublishedMaterialAsync("Uvod");
        await _attachments.AddAsync(new MaterialAttachment(
            Guid.NewGuid(), material.Id, "Predavanje 1.PPTX",
            "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            size, Guid.NewGuid().ToString("N")));

        var (_, output) = await ShowAsync(Student, material.Id);

        Assert.That(output, Does.Contain(
            $"  - Predavanje 1.PPTX (application/vnd.openxmlformats-officedocument.presentationml.presentation, {expectedSize})"));
    }

    [Test]
    public async Task ShowAsync_AttachmentDoesNotShowStorageKey()
    {
        var material = await AddPublishedMaterialAsync("Uvod");
        var storageKey = Guid.NewGuid().ToString("N");
        await _attachments.AddAsync(new MaterialAttachment(
            Guid.NewGuid(), material.Id, "skripta.pdf", "application/pdf", 10, storageKey));

        var (_, output) = await ShowAsync(Student, material.Id);

        Assert.That(output, Does.Not.Contain(storageKey));
    }

    [Test]
    public async Task ShowAsync_EmptyMaterial_PrintsEmptyStates()
    {
        var material = await AddPublishedMaterialAsync(description: string.Empty);

        var (_, output) = await ShowAsync(Student, material.Id);

        Assert.Multiple(() =>
        {
            Assert.That(output, Does.Contain("Opis: (bez opisa)"));
            Assert.That(output, Does.Contain("Spoljne veze (0):"));
            Assert.That(output, Does.Contain("  (nema veza)"));
            Assert.That(output, Does.Contain("Prilozi (0):"));
            Assert.That(output, Does.Contain("  (nema priloga)"));
        });
    }

    [Test]
    public async Task ShowAsync_UserNotMember_PrintsAccessMessageAndNoContent()
    {
        var material = await AddPublishedMaterialAsync("Tajni opis");

        var (result, output) = await ShowAsync(Outsider, material.Id);

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
            Assert.That(output, Is.EqualTo(
                "Materijal nije dostupan: Materijal mogu da otvore samo studenti upisani na izvođenje predmeta."
                + Environment.NewLine));
            Assert.That(output, Does.Not.Contain("Tajni opis"));
            Assert.That(output, Does.Not.Contain("Vežbe 1"));
        });
    }

    [Test]
    public async Task ShowAsync_DraftOrUnknownMaterial_PrintsNotAvailable()
    {
        var draft = new Material(Guid.NewGuid(), Offering, "Nacrt", "opis nacrta");
        await _materials.AddAsync(draft);

        var (draftResult, draftOutput) = await ShowAsync(Student, draft.Id);
        var (unknownResult, unknownOutput) = await ShowAsync(Student, Guid.NewGuid());

        Assert.Multiple(() =>
        {
            Assert.That(draftResult.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
            Assert.That(unknownResult.Error.Code, Is.EqualTo("materijal.nije_pronadjen"));
            Assert.That(draftOutput, Is.EqualTo("Materijal nije dostupan: ne postoji ili nije objavljen." + Environment.NewLine));
            Assert.That(unknownOutput, Is.EqualTo(draftOutput));
        });
    }

    [Test]
    public async Task ShowAsync_CanceledRequest_PrintsCanceledMessageAndNoContent()
    {
        var material = await AddPublishedMaterialAsync("Uvod");
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var (result, output) = await ShowAsync(Student, material.Id, cts.Token);

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
            Assert.That(output, Is.EqualTo("Materijal nije dostupan: Zahtev je otkazan." + Environment.NewLine));
        });
    }
}
