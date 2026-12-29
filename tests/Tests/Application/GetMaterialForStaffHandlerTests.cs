using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009: podaci materijala za nastavno osoblje. Korisnik bez prava ne sme da sazna ništa o materijalu.
/// </summary>
[TestFixture]
public sealed class GetMaterialForStaffHandlerTests
{
    private static readonly Guid Offering = Guid.NewGuid();
    private static readonly Guid OtherOffering = Guid.NewGuid();
    private static readonly Guid Teacher = Guid.NewGuid();
    private static readonly Guid OtherOfferingTeacher = Guid.NewGuid();
    private static readonly DateTimeOffset ModifiedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private const string DeniedMessage = "Podatke materijala vidi samo nastavno osoblje izvođenja.";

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

    private static InMemoryOfferingStaffChecker Staff() =>
        new([(Teacher, Offering), (OtherOfferingTeacher, OtherOffering)]);

    private GetMaterialForStaffHandler CreateHandler() => new(_materials, _links, _attachments, Staff());

    private async Task<Material> AddMaterialAsync()
    {
        var material = new Material(Guid.NewGuid(), Offering, "Vežbe 1", "Uvod u predmet");
        await _materials.AddAsync(material);
        return material;
    }

    private Task AddAttachmentAsync(Guid materialId, string name) =>
        _attachments.AddAsync(new MaterialAttachment(
            Guid.NewGuid(), materialId, name, "application/pdf", 1234, Guid.NewGuid().ToString("N")));

    private Task AddLinkAsync(Guid materialId, string url) =>
        _links.AddAsync(new MaterialExternalLink(Guid.NewGuid(), materialId, url));

    // Uz kod i poruku proverava da rezultat ne nosi nijedan podatak materijala.
    private static void AssertFailure(MaterialResult<StaffMaterialDetails> result, string code, string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(result.Value.Id, Is.EqualTo(Guid.Empty));
            Assert.That(result.Value.Name, Is.Empty);
            Assert.That(result.Value.Description, Is.Empty);
            Assert.That(result.Value.LastModifiedAt, Is.Null);
            Assert.That(result.Value.Links, Is.Empty);
            Assert.That(result.Value.Attachments, Is.Empty);
        });
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_Staff_ReturnsAllMaterialData()
    {
        var material = await AddMaterialAsync();
        material.UpdateDetails("Vežbe 2", "Novi opis", ModifiedAt);
        await _materials.UpdateAsync(material);
        await AddLinkAsync(material.Id, "https://example.org/video");
        await AddAttachmentAsync(material.Id, "skripta.pdf");

        var result = await CreateHandler().HandleAsync(new GetMaterialForStaffQuery(Teacher, material.Id));

        Assert.That(result.IsSuccess, Is.True, result.Error.Message);
        var details = result.Value;
        Assert.Multiple(() =>
        {
            Assert.That(details.Id, Is.EqualTo(material.Id));
            Assert.That(details.Name, Is.EqualTo("Vežbe 2"));
            Assert.That(details.Description, Is.EqualTo("Novi opis"));
            Assert.That(details.LastModifiedAt, Is.EqualTo(ModifiedAt));
            Assert.That(details.Links.Single().Url, Is.EqualTo("https://example.org/video"));
            Assert.That(details.Attachments.Single().OriginalFileName, Is.EqualTo("skripta.pdf"));
            Assert.That(details.Attachments.Single().ContentType, Is.EqualTo("application/pdf"));
            Assert.That(details.Attachments.Single().SizeInBytes, Is.EqualTo(1234));
        });
    }

    // Za razliku od studenta (US-11), osoblje vidi i nacrt i povučen materijal.
    [TestCase(MaterialPublicationState.Draft)]
    [TestCase(MaterialPublicationState.Published)]
    [TestCase(MaterialPublicationState.Withdrawn)]
    public async Task HandleAsync_Staff_SeesMaterialInEveryState(MaterialPublicationState state)
    {
        var material = await AddMaterialAsync();
        if (state != MaterialPublicationState.Draft)
            material.Publish();
        if (state == MaterialPublicationState.Withdrawn)
            material.Withdraw();
        await _materials.UpdateAsync(material);

        var result = await CreateHandler().HandleAsync(new GetMaterialForStaffQuery(Teacher, material.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That(result.Value.PublicationState, Is.EqualTo(state));
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_MaterialWithoutLinksAndAttachments_ReturnsEmptyLists()
    {
        var material = await AddMaterialAsync();

        var result = await CreateHandler().HandleAsync(new GetMaterialForStaffQuery(Teacher, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.Value.LastModifiedAt, Is.Null);
            Assert.That(result.Value.Links, Is.Empty);
            Assert.That(result.Value.Attachments, Is.Empty);
        });
    }

    [Test]
    public async Task HandleAsync_ReturnsOnlyOwnSourcesInAlphabeticalOrder()
    {
        var material = await AddMaterialAsync();
        var other = await AddMaterialAsync();
        await AddAttachmentAsync(material.Id, "b.pdf");
        await AddAttachmentAsync(material.Id, "A.pdf");
        await AddAttachmentAsync(other.Id, "tudji.pdf");
        await AddLinkAsync(material.Id, "https://example.org/b");
        await AddLinkAsync(material.Id, "https://example.org/A");
        await AddLinkAsync(other.Id, "https://example.org/tudja");

        var result = await CreateHandler().HandleAsync(new GetMaterialForStaffQuery(Teacher, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(
                result.Value.Attachments.Select(a => a.OriginalFileName),
                Is.EqualTo(new[] { "A.pdf", "b.pdf" }));
            Assert.That(
                result.Value.Links.Select(l => l.Url),
                Is.EqualTo(new[] { "https://example.org/A", "https://example.org/b" }));
        });
    }

    // Negativno ponašanje

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFound()
    {
        var result = await CreateHandler().HandleAsync(new GetMaterialForStaffQuery(Teacher, Guid.NewGuid()));

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal nije pronađen.");
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        var material = await AddMaterialAsync();

        var result = await CreateHandler().HandleAsync(
            new GetMaterialForStaffQuery(OtherOfferingTeacher, material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", DeniedMessage);
    }

    [Test]
    public async Task HandleAsync_MissingUser_IsDeniedWithoutAskingStaffChecker()
    {
        var material = await AddMaterialAsync();
        var checker = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);
        var handler = new GetMaterialForStaffHandler(_materials, _links, _attachments, checker.Object);

        var result = await handler.HandleAsync(new GetMaterialForStaffQuery(Guid.Empty, material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", DeniedMessage);
        checker.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_UserWithoutAccess_LinksAndAttachmentsAreNotRead()
    {
        var material = await AddMaterialAsync();
        var links = new Mock<IMaterialExternalLinkRepository>(MockBehavior.Strict);
        var attachments = new Mock<IMaterialAttachmentRepository>(MockBehavior.Strict);
        var handler = new GetMaterialForStaffHandler(_materials, links.Object, attachments.Object, Staff());

        var result = await handler.HandleAsync(new GetMaterialForStaffQuery(Guid.NewGuid(), material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", DeniedMessage);
        links.VerifyNoOtherCalls();
        attachments.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledNotAccessDenied()
    {
        var material = await AddMaterialAsync();

        var result = await CreateHandler().HandleAsync(
            new GetMaterialForStaffQuery(Teacher, material.Id),
            new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
    }
}
