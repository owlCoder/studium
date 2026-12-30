using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;
using Moq;
using NUnit.Framework;

namespace Tests.Application;

/// <summary>
/// ST-009, US-07 (tačke 1 i 2): uklanjanje priloga iz materijala i brisanje datoteke iz skladišta.
/// </summary>
[TestFixture]
public sealed class RemoveMaterialAttachmentHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OtherUserId = Guid.NewGuid();

    private const string DeniedMessage = "Samo nastavno osoblje izvođenja može uklanjati priloge materijala.";

    private string _root = null!;
    private LocalDiskAttachmentFileStorage _storage = null!;
    private InMemoryMaterialRepository _materials = null!;
    private InMemoryMaterialAttachmentRepository _attachments = null!;
    private Material _material = null!;

    [SetUp]
    public async Task SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-us07-" + Guid.NewGuid().ToString("N"));
        _storage = new LocalDiskAttachmentFileStorage(_root);
        _materials = new InMemoryMaterialRepository();
        _attachments = new InMemoryMaterialAttachmentRepository();
        _material = new Material(Guid.NewGuid(), Guid.NewGuid(), "Predavanje 1", string.Empty);
        await _materials.AddAsync(_material);
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private RemoveMaterialAttachmentHandler CreateHandler(
        IMaterialAttachmentRepository? attachments = null,
        IAttachmentFileStorage? storage = null) =>
        new(
            _materials,
            attachments ?? _attachments,
            storage ?? _storage,
            new InMemoryOfferingStaffChecker([(TeacherId, _material.CourseOfferingId)]));

    // Prilog sa stvarno sačuvanim sadržajem u skladištu, kao posle otpremanja (US-04).
    private async Task<MaterialAttachment> AddAttachmentAsync(Guid materialId, string name = "skripta.pdf")
    {
        var key = (await _storage.SaveAsync(new MemoryStream(new byte[] { 1, 2, 3 }))).Value;
        var attachment = new MaterialAttachment(
            Guid.NewGuid(), materialId, name, "application/pdf", 3, key);
        await _attachments.AddAsync(attachment);
        return attachment;
    }

    private async Task<bool> ContentExistsAsync(MaterialAttachment attachment)
    {
        var opened = await _storage.OpenReadAsync(attachment.StorageKey);
        await using var stream = opened.Value;
        return opened.IsSuccess;
    }

    // Neuspeh sa očekivanim kodom; poruka se proverava posebno tamo gde je bitna.
    private static void AssertFailure(MaterialResult<Unit> result, string expectedCode)
    {
        Assert.That(result.IsFailure, Is.True, $"Očekivan neuspeh sa kodom '{expectedCode}'.");
        Assert.That(result.Error.Code, Is.EqualTo(expectedCode));
    }

    // Otkazivanje

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledAndKeepsAttachment()
    {
        var attachment = await AddAttachmentAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id),
            new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan");
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsSuccess, Is.True);
        Assert.That(await ContentExistsAsync(attachment), Is.True);
    }

    // Pozitivno ponašanje

    [Test]
    public async Task HandleAsync_TeacherRemovesAttachment_RecordIsRemoved()
    {
        var attachment = await AddAttachmentAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsFailure, Is.True);
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_OtherAttachmentsOfMaterialStay()
    {
        var removed = await AddAttachmentAsync(_material.Id, "staro.pdf");
        var kept = await AddAttachmentAsync(_material.Id, "aktuelno.pdf");

        await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, removed.Id));

        var left = await _attachments.ListByMaterialAsync(_material.Id);
        Assert.That(left.Select(a => a.Id), Is.EqualTo(new[] { kept.Id }));
    }

    // Granično ponašanje

    [Test]
    public async Task HandleAsync_RemovingSameAttachmentTwice_SecondTimeIsNotFound()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        var handler = CreateHandler();
        var command = new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id);

        var first = await handler.HandleAsync(command);
        var second = await handler.HandleAsync(command);

        Assert.That(first.IsSuccess, Is.True);
        AssertFailure(second, "prilog.nije_pronadjen");
    }

    [Test]
    public async Task HandleAsync_AttachmentRemovedByConcurrentRequest_IsNotFound()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        var repository = new Mock<IMaterialAttachmentRepository>();
        repository
            .Setup(r => r.GetByIdAsync(attachment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialAttachment>.Success(attachment));
        repository
            .Setup(r => r.RemoveAsync(attachment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure(
                "prilog.nije_pronadjen", "Prilog ne postoji ili je već uklonjen.", new Unit()));

        var result = await CreateHandler(repository.Object).HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        AssertFailure(result, "prilog.nije_pronadjen");
    }

    [Test]
    public async Task HandleAsync_AttachmentLookupCancelled_ReportsCancellationNotNotFound()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        var repository = new Mock<IMaterialAttachmentRepository>();
        repository
            .Setup(r => r.GetByIdAsync(attachment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialAttachment>.Failure(
                "zahtev.otkazan", "Zahtev je otkazan.", new MaterialAttachment()));

        var result = await CreateHandler(repository.Object).HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        AssertFailure(result, "zahtev.otkazan");
        repository.Verify(
            r => r.RemoveAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Test]
    public async Task HandleAsync_LastAttachment_MaterialStaysWithoutAttachments()
    {
        var attachment = await AddAttachmentAsync(_material.Id);

        await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        Assert.That((await _materials.GetByIdAsync(_material.Id)).IsSuccess, Is.True);
        Assert.That(await _attachments.ListByMaterialAsync(_material.Id), Is.Empty);
    }

    // Negativno ponašanje

    [Test]
    public async Task HandleAsync_UnknownMaterial_ReturnsMaterialNotFoundAndRemovesNothing()
    {
        var attachment = await AddAttachmentAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, Guid.NewGuid(), attachment.Id));

        AssertFailure(result, "materijal.nije_pronadjen");
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_UnknownAttachment_ReturnsAttachmentNotFound()
    {
        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, Guid.NewGuid()));

        AssertFailure(result, "prilog.nije_pronadjen");
    }

    [Test]
    public async Task HandleAsync_AttachmentOfAnotherMaterial_IsNotRemoved()
    {
        var otherMaterial = new Material(Guid.NewGuid(), _material.CourseOfferingId, "Predavanje 2", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var foreign = await AddAttachmentAsync(otherMaterial.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, foreign.Id));

        AssertFailure(result, "prilog.nije_pronadjen");
        Assert.That((await _attachments.GetByIdAsync(foreign.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_AttachmentOfAnotherMaterial_LooksExactlyLikeUnknownAttachment()
    {
        // Odgovor ne sme da otkrije da prilog postoji, ali pripada drugom materijalu.
        var otherMaterial = new Material(Guid.NewGuid(), _material.CourseOfferingId, "Predavanje 2", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var foreign = await AddAttachmentAsync(otherMaterial.Id);
        var handler = CreateHandler();

        var forForeign = await handler.HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, foreign.Id));
        var forUnknown = await handler.HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, Guid.NewGuid()));

        Assert.Multiple(() =>
        {
            Assert.That(forForeign.Error.Code, Is.EqualTo(forUnknown.Error.Code));
            Assert.That(forForeign.Error.Message, Is.EqualTo(forUnknown.Error.Message));
        });
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_IsDeniedAndRemovesNothing()
    {
        var attachment = await AddAttachmentAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(OtherUserId, _material.Id, attachment.Id));

        AssertFailure(result, "materijal.pristup_odbijen");
        Assert.That(result.Error.Message, Is.EqualTo(DeniedMessage));
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_StaffOfAnotherOffering_IsDenied()
    {
        var otherMaterial = new Material(Guid.NewGuid(), Guid.NewGuid(), "Tudji materijal", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var attachment = await AddAttachmentAsync(otherMaterial.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, otherMaterial.Id, attachment.Id));

        AssertFailure(result, "materijal.pristup_odbijen");
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_EmptyUserId_IsDenied()
    {
        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(Guid.Empty, _material.Id, Guid.NewGuid()));

        AssertFailure(result, "materijal.pristup_odbijen");
    }

    [Test]
    public async Task HandleAsync_UserNotStaffAndUnknownAttachment_IsDeniedNotNotFound()
    {
        // Korisnik bez prava ne sme da sazna da li prilog postoji.
        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(OtherUserId, _material.Id, Guid.NewGuid()));

        AssertFailure(result, "materijal.pristup_odbijen");
    }

    // US-07, tačka 2: brisanje datoteke iz skladišta

    [Test]
    public async Task HandleAsync_Removed_FileIsDeletedFromStorage()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        Assert.That(await ContentExistsAsync(attachment), Is.True);

        await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        Assert.That(await ContentExistsAsync(attachment), Is.False);
        Assert.That(Directory.GetFiles(_root), Is.Empty);
    }

    [Test]
    public async Task HandleAsync_Removed_FilesOfOtherAttachmentsStay()
    {
        var removed = await AddAttachmentAsync(_material.Id, "staro.pdf");
        var kept = await AddAttachmentAsync(_material.Id, "aktuelno.pdf");

        await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, removed.Id));

        Assert.That(await ContentExistsAsync(removed), Is.False);
        Assert.That(await ContentExistsAsync(kept), Is.True);
    }

    [Test]
    public async Task HandleAsync_DeletingFileFails_AttachmentIsStillRemoved()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<bool>.Failure(
                "prilog.cuvanje_neuspesno", "Datoteka je zaključana.", false));

        var result = await CreateHandler(storage: storage.Object).HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsFailure, Is.True);
    }

    [Test]
    public async Task HandleAsync_FileAlreadyMissing_AttachmentIsStillRemoved()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        await _storage.DeleteAsync(attachment.StorageKey);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        Assert.That(result.IsSuccess, Is.True);
        Assert.That((await _attachments.GetByIdAsync(attachment.Id)).IsFailure, Is.True);
    }

    [Test]
    public async Task HandleAsync_RecordIsRemovedBeforeFile()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        var recordExistedWhenFileWasDeleted = true;
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.DeleteAsync(attachment.StorageKey, It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                recordExistedWhenFileWasDeleted = (await _attachments.GetByIdAsync(attachment.Id)).IsSuccess;
                return MaterialResult<bool>.Success(true);
            });

        await CreateHandler(storage: storage.Object).HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        Assert.That(recordExistedWhenFileWasDeleted, Is.False);
        storage.Verify(s => s.DeleteAsync(attachment.StorageKey, CancellationToken.None), Times.Once);
    }

    [Test]
    public async Task HandleAsync_UserNotStaff_FileStays()
    {
        var attachment = await AddAttachmentAsync(_material.Id);

        var result = await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(OtherUserId, _material.Id, attachment.Id));

        AssertFailure(result, "materijal.pristup_odbijen");
        Assert.That(await ContentExistsAsync(attachment), Is.True);
    }

    [Test]
    public async Task HandleAsync_AttachmentOfAnotherMaterial_FileStays()
    {
        var otherMaterial = new Material(Guid.NewGuid(), _material.CourseOfferingId, "Predavanje 2", string.Empty);
        await _materials.AddAsync(otherMaterial);
        var foreign = await AddAttachmentAsync(otherMaterial.Id);

        await CreateHandler().HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, foreign.Id));

        Assert.That(await ContentExistsAsync(foreign), Is.True);
    }

    [Test]
    public async Task HandleAsync_RemovedByConcurrentRequest_FileIsNotDeletedTwice()
    {
        var attachment = await AddAttachmentAsync(_material.Id);
        var repository = new Mock<IMaterialAttachmentRepository>();
        repository
            .Setup(r => r.GetByIdAsync(attachment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<MaterialAttachment>.Success(attachment));
        repository
            .Setup(r => r.RemoveAsync(attachment.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure(
                "prilog.nije_pronadjen", "Prilog ne postoji ili je već uklonjen.", new Unit()));
        var storage = new Mock<IAttachmentFileStorage>();

        await CreateHandler(repository.Object, storage.Object).HandleAsync(
            new RemoveMaterialAttachmentCommand(TeacherId, _material.Id, attachment.Id));

        storage.Verify(
            s => s.DeleteAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
