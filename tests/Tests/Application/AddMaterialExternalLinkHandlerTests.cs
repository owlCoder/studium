using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-03: dodavanje spoljne veze materijalu. Greške se proveravaju kroz
/// <see cref="MaterialResult{TValue}"/> (kod i poruka), bez izuzetaka (ADR-0005).
/// </summary>
[TestFixture]
public sealed class AddMaterialExternalLinkHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialExternalLinkRepository _links = null!;
    private Material _material = null!;

    [SetUp]
    public async Task SetUp()
    {
        _materials = new InMemoryMaterialRepository();
        _links = new InMemoryMaterialExternalLinkRepository();
        _material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty);
        await _materials.AddAsync(_material);
    }

    private InMemoryOfferingStaffChecker Staff() => new([(TeacherId, _material.CourseOfferingId)]);

    private AddMaterialExternalLinkHandler CreateHandler() => new(_materials, _links, Staff());

    private Task<MaterialResult<Guid>> AddAsync(Guid userId, string url, Guid? materialId = null) =>
        CreateHandler().HandleAsync(
            new AddMaterialExternalLinkCommand(userId, materialId ?? _material.Id, url));

    private static void AssertFailure(MaterialResult<Guid> result, string code, string messagePart)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Does.Contain(messagePart));
            Assert.That(result.Value, Is.EqualTo(Guid.Empty));
        });
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_TeacherAddsLink_LinkIsSavedForMaterial()
    {
        var result = await AddAsync(TeacherId, "https://example.org/video-1");

        Assert.That(result.IsSuccess, Is.True);
        var saved = (await _links.GetByIdAsync(result.Value)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(saved.MaterialId, Is.EqualTo(_material.Id));
            Assert.That(saved.Url.AbsoluteUri, Is.EqualTo("https://example.org/video-1"));
        });
    }

    [Test]
    public async Task HandleAsync_TwoLinks_BothAreListedForMaterial()
    {
        await AddAsync(TeacherId, "https://example.org/1");
        await AddAsync(TeacherId, "http://example.org/2");

        var links = await _links.ListByMaterialAsync(_material.Id);

        Assert.That(
            links.Select(l => l.Url.AbsoluteUri),
            Is.EquivalentTo(new[] { "https://example.org/1", "http://example.org/2" }));
    }

    [Test]
    public async Task HandleAsync_TrimsAddress()
    {
        var result = await AddAsync(TeacherId, "  https://example.org/a  ");

        var saved = (await _links.GetByIdAsync(result.Value)).Value;
        Assert.That(saved.Url.AbsoluteUri, Is.EqualTo("https://example.org/a"));
    }

    // Negativno ponašanje

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsNotFoundAndSavesNothing()
    {
        var unknownMaterialId = Guid.NewGuid();

        var result = await AddAsync(TeacherId, "https://example.org/video", unknownMaterialId);

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal ne postoji.");
        Assert.That(await _links.ListByMaterialAsync(unknownMaterialId), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_UserNotOnStaff_IsDeniedAndSavesNothing()
    {
        var result = await AddAsync(OtherUserId, "https://example.org/video");

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja");
        Assert.That(await _links.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_TeacherOfAnotherOffering_IsDenied()
    {
        var otherMaterial = new Material(Guid.NewGuid(), Guid.NewGuid(), "Drugi predmet", string.Empty);
        await _materials.AddAsync(otherMaterial);

        var result = await AddAsync(TeacherId, "https://example.org/video", otherMaterial.Id);

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja");
        Assert.That(await _links.ListByMaterialAsync(otherMaterial.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_EmptyUser_IsDenied()
    {
        var result = await AddAsync(Guid.Empty, "https://example.org/video");

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja");
        Assert.That(await _links.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [TestCase("www.example.org", "Adresa veze mora biti puna adresa")]
    [TestCase("javascript:alert(1)", "http:// ili https://")]
    [TestCase("", "Adresa veze je obavezna.")]
    public async Task HandleAsync_InvalidAddress_IsRejectedAndSavesNothing(string url, string messagePart)
    {
        var result = await AddAsync(TeacherId, url);

        AssertFailure(result, "veza.validacija", messagePart);
        Assert.That(await _links.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_UserWithoutRightsGetsDenialBeforeAddressCheck()
    {
        var result = await AddAsync(OtherUserId, "www.example.org");

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja");
    }

    [Test]
    public async Task HandleAsync_UnknownMaterialIsReportedBeforeAccessCheck()
    {
        var result = await AddAsync(OtherUserId, "www.example.org", Guid.NewGuid());

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal ne postoji.");
    }

    [Test]
    public async Task HandleAsync_CanceledRequest_ReturnsCanceledNotAccessDenied()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await CreateHandler().HandleAsync(
            new AddMaterialExternalLinkCommand(TeacherId, _material.Id, "https://example.org/video"),
            cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(await _links.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_CanceledRequest_IsReportedBeforeMaterialAndAccessCheck()
    {
        var materials = new Mock<IMaterialRepository>(MockBehavior.Strict);
        var links = new Mock<IMaterialExternalLinkRepository>(MockBehavior.Strict);
        var staff = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);
        var handler = new AddMaterialExternalLinkHandler(materials.Object, links.Object, staff.Object);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var result = await handler.HandleAsync(
            new AddMaterialExternalLinkCommand(OtherUserId, Guid.NewGuid(), "www.example.org"),
            cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        materials.VerifyNoOtherCalls();
        links.VerifyNoOtherCalls();
        staff.VerifyNoOtherCalls();
    }

    [TestCase("veza.duplikat", "Veza sa identifikatorom")]
    [TestCase("zahtev.otkazan", "Zahtev je otkazan.")]
    public async Task HandleAsync_StorageFailure_IsPassedToCaller(string code, string message)
    {
        var links = new Mock<IMaterialExternalLinkRepository>();
        links
            .Setup(l => l.AddAsync(It.IsAny<MaterialExternalLink>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure(code, message, new Unit()));
        var handler = new AddMaterialExternalLinkHandler(_materials, links.Object, Staff());

        var result = await handler.HandleAsync(
            new AddMaterialExternalLinkCommand(TeacherId, _material.Id, "https://example.org/video"));

        AssertFailure(result, code, message);
    }

    [Test]
    public async Task HandleAsync_InvalidAddress_StorageIsNotCalled()
    {
        var links = new Mock<IMaterialExternalLinkRepository>(MockBehavior.Strict);
        var handler = new AddMaterialExternalLinkHandler(_materials, links.Object, Staff());

        await handler.HandleAsync(new AddMaterialExternalLinkCommand(TeacherId, _material.Id, "www.example.org"));

        links.VerifyNoOtherCalls();
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_SameAddressTwice_IsSavedAsTwoLinks()
    {
        var first = await AddAsync(TeacherId, "https://example.org/isto");
        var second = await AddAsync(TeacherId, "https://example.org/isto");

        Assert.Multiple(async () =>
        {
            Assert.That(first.IsSuccess && second.IsSuccess, Is.True);
            Assert.That(first.Value, Is.Not.EqualTo(second.Value));
            Assert.That(await _links.ListByMaterialAsync(_material.Id), Has.Count.EqualTo(2));
        });
    }

    [Test]
    public async Task HandleAsync_MinimalAbsoluteAddress_IsAccepted()
    {
        var result = await AddAsync(TeacherId, "http://a");

        Assert.That(result.IsSuccess, Is.True);
    }
}
