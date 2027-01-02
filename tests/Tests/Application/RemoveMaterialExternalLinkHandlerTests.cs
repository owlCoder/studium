using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-07 (tačka 1): uklanjanje spoljne veze iz materijala.
/// Greške se vraćaju kao MaterialResult (ADR-0005), ne kao izuzeci.
/// </summary>
[TestFixture]
public sealed class RemoveMaterialExternalLinkHandlerTests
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

    private RemoveMaterialExternalLinkHandler CreateHandler(IMaterialExternalLinkRepository? links = null) =>
        new(
            _materials,
            links ?? _links,
            new InMemoryOfferingStaffChecker([(TeacherId, _material.CourseOfferingId)]));

    private async Task<MaterialExternalLink> AddLinkAsync(Guid materialId, string url = "https://example.org/video")
    {
        var link = new MaterialExternalLink(Guid.NewGuid(), materialId, url);
        await _links.AddAsync(link);
        return link;
    }

    private static void AssertFailure(MaterialResult<Unit> result, string code, string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
        });
    }

    private const string AccessDeniedMessage = "Samo nastavno osoblje izvođenja može uklanjati spoljne veze materijala.";

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_TeacherRemovesLink_LinkIsRemoved()
    {
        var link = await AddLinkAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, link.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _links.GetByIdAsync(link.Id)).Error.Code, Is.EqualTo("veza.nije_pronadjena"));
    }

    [Test]
    public async Task HandleAsync_OtherLinksOfMaterialStay()
    {
        var removed = await AddLinkAsync(_material.Id, "https://example.org/staro");
        var kept = await AddLinkAsync(_material.Id, "https://example.org/aktuelno");

        await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, removed.Id));

        var left = await _links.ListByMaterialAsync(_material.Id);
        Assert.That(left.Select(l => l.Id), Is.EqualTo(new[] { kept.Id }));
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_RemovingSameLinkTwice_SecondTimeIsNotFound()
    {
        var link = await AddLinkAsync(_material.Id);
        var handler = CreateHandler();
        var command = new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, link.Id);

        var first = await handler.HandleAsync(command);
        var second = await handler.HandleAsync(command);

        Assert.That(first.IsSuccess, Is.True);
        AssertFailure(second, "veza.nije_pronadjena", "Veza ne postoji.");
    }

    [Test]
    public async Task HandleAsync_LinkReadFails_ReturnsRepositoryErrorAndRemovesNothing()
    {
        var link = await AddLinkAsync(_material.Id);
        var repository = new Mock<IMaterialExternalLinkRepository>();
        repository
            .Setup(r => r.GetByIdAsync(link.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialExternalLink>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", new MaterialExternalLink()));

        var result = await CreateHandler(repository.Object).HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, link.Id));

        Assert.That(result.Error.Code, Is.EqualTo("zahtev.otkazan"));
        repository.Verify(r => r.RemoveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_LinkRemovedByConcurrentRequest_IsNotFound()
    {
        var link = await AddLinkAsync(_material.Id);
        var repository = new Mock<IMaterialExternalLinkRepository>();
        repository
            .Setup(r => r.GetByIdAsync(link.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialExternalLink>.Success(link));
        repository
            .Setup(r => r.RemoveAsync(link.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var result = await CreateHandler(repository.Object).HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, link.Id));

        AssertFailure(result, "veza.nije_pronadjena", "Veza ne postoji.");
    }

    [Test]
    public async Task HandleAsync_LastLink_MaterialStaysWithoutLinks()
    {
        var link = await AddLinkAsync(_material.Id);

        await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, link.Id));

        Assert.That((await _materials.GetByIdAsync(_material.Id)).IsSuccess, Is.True);
        Assert.That(await _links.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledBeforeAnyCheckAndRemovesNothing()
    {
        var link = await AddLinkAsync(_material.Id);
        var links = new Mock<IMaterialExternalLinkRepository>(MockBehavior.Strict);
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        // Korisnik nije u osoblju: otkazan zahtev se ipak ne prijavljuje kao odbijen pristup.
        var result = await CreateHandler(links.Object).HandleAsync(
            new RemoveMaterialExternalLinkCommand(OtherUserId, _material.Id, link.Id), cts.Token);

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        links.VerifyNoOtherCalls();
        Assert.That((await _links.GetByIdAsync(link.Id)).IsSuccess, Is.True);
    }

    // Negativno ponašanje

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsMaterialNotFoundAndRemovesNothing()
    {
        var link = await AddLinkAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, Guid.NewGuid(), link.Id));

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal ne postoji.");
        Assert.That((await _links.GetByIdAsync(link.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_UnknownLink_ReturnsLinkNotFound()
    {
        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, Guid.NewGuid()));

        AssertFailure(result, "veza.nije_pronadjena", "Veza ne postoji.");
    }

    [Test]
    public async Task HandleAsync_LinkOfAnotherMaterial_IsNotRemoved()
    {
        var otherMaterial = new Material(Guid.NewGuid(), _material.CourseOfferingId, "Predavanje 2", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var foreign = await AddLinkAsync(otherMaterial.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, _material.Id, foreign.Id));

        AssertFailure(result, "veza.nije_pronadjena", "Veza ne postoji.");
        Assert.That((await _links.GetByIdAsync(foreign.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndRemovesNothing()
    {
        var link = await AddLinkAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(OtherUserId, _material.Id, link.Id));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
        Assert.That((await _links.GetByIdAsync(link.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        var otherMaterial = new Material(Guid.NewGuid(), Guid.NewGuid(), "Tudji materijal", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var link = await AddLinkAsync(otherMaterial.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(TeacherId, otherMaterial.Id, link.Id));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
        Assert.That((await _links.GetByIdAsync(link.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_EmptyUserId_IsDenied()
    {
        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(Guid.Empty, _material.Id, Guid.NewGuid()));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
    }

    [Test]
    public async Task HandleAsync_UserNotStaffAndUnknownLink_IsDeniedNotNotFound()
    {
        // Korisnik bez prava ne sme da sazna da li veza postoji.
        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialExternalLinkCommand(OtherUserId, _material.Id, Guid.NewGuid()));

        AssertFailure(result, "materijal.pristup_odbijen", AccessDeniedMessage);
    }
}
