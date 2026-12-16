using System.Text;
using Moq;
using NUnit.Framework;
using Application.Materials;
using Domain.Materials;
using Infrastructure.Materials;

namespace Tests.Application;

/// <summary>
/// ST-009, US-08: objava materijala.
/// Greške se vraćaju kao MaterialResult (ADR-0005), ne kao izuzeci.
/// </summary>
[TestFixture]
public sealed class PublishMaterialHandlerTests
{
    private static readonly Guid TeacherId = Guid.NewGuid();
    private static readonly Guid OfferingId = Guid.NewGuid();

    private string _root = null!;

    [SetUp]
    public void SetUp()
    {
        _root = Path.Combine(Path.GetTempPath(), "studium-us08-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }

    private static InMemoryOfferingStaffChecker StaffOnOffering() =>
        new([(TeacherId, OfferingId)]);

    private static Material Draft() =>
        new(Guid.NewGuid(), OfferingId, "Predavanje 1", "Uvod");

    /// <summary>
    /// Handler bez priloga: skladište je strogi mock, pa svaki neočekivani poziv obara test.
    /// </summary>
    private static PublishMaterialHandler CreateHandler(
        IMaterialRepository materials,
        IOfferingStaffChecker staffChecker,
        IMaterialAttachmentRepository? attachments = null,
        IAttachmentFileStorage? fileStorage = null) =>
        new(
            materials,
            attachments ?? new InMemoryMaterialAttachmentRepository(),
            fileStorage ?? new Mock<IAttachmentFileStorage>(MockBehavior.Strict).Object,
            staffChecker);

    private static Mock<IMaterialRepository> RepositoryWith(Material material)
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.GetByIdAsync(material.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Success(material));
        repository
            .Setup(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Success(new Unit()));
        return repository;
    }

    private static void VerifyNothingSaved(Mock<IMaterialRepository> repository) =>
        repository.Verify(x => x.UpdateAsync(
            It.IsAny<Material>(),
            It.IsAny<CancellationToken>()), Times.Never);

    private static MemoryStream Content(string text) => new(Encoding.UTF8.GetBytes(text));

    private static void AssertFailure(MaterialResult<Unit> result, string code, string message)
    {
        Assert.Multiple(() =>
        {
            Assert.That(result.IsFailure, Is.True);
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
        });
    }

    // --- Promena stanja iz nacrta u objavljen (tačka 1) ---

    [Test]
    public async Task HandleAsync_TeacherPublishesDraftAndSavesIt()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = CreateHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.IsSuccess, Is.True);
        repository.Verify(x => x.UpdateAsync(
            It.Is<Material>(m =>
                m.Id == material.Id &&
                m.PublicationState == MaterialPublicationState.Published),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task HandleAsync_PublishedStateIsStoredInRepository()
    {
        var repository = new InMemoryMaterialRepository();
        var material = Draft();
        await repository.AddAsync(material);
        var handler = CreateHandler(repository, StaffOnOffering());

        await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));
        var saved = (await repository.GetByIdAsync(material.Id)).Value;

        Assert.That(saved.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
    }

    [Test]
    public async Task HandleAsync_PublishesOnlyRequestedMaterial()
    {
        var repository = new InMemoryMaterialRepository();
        var target = Draft();
        var other = Draft();
        await repository.AddAsync(target);
        await repository.AddAsync(other);
        var handler = CreateHandler(repository, StaffOnOffering());

        await handler.HandleAsync(new PublishMaterialCommand(TeacherId, target.Id));
        var savedOther = (await repository.GetByIdAsync(other.Id)).Value;

        Assert.That(savedOther.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
    }

    [Test]
    public async Task HandleAsync_UnknownMaterialReturnsNotFoundWithoutAskingStaffChecker()
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Failure("materijal.nije_pronadjen", "Materijal ne postoji.", new Material()));
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = CreateHandler(repository.Object, checker.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, Guid.NewGuid()));

        AssertFailure(result, "materijal.nije_pronadjen", "Materijal nije pronađen.");
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_AlreadyPublishedReturnsNotDraftAndSavesNothing()
    {
        var material = Draft();
        material.Publish();
        var repository = RepositoryWith(material);
        var handler = CreateHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "materijal.nije_nacrt", "Objaviti se može samo nacrt ili povučen materijal.");
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        VerifyNothingSaved(repository);
    }

    // --- Provera nastavnog osoblja izvođenja, ST-005 (tačka 1) ---

    [Test]
    public async Task HandleAsync_RejectsUserWhoIsNotStaffAndSavesNothing()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = CreateHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.NewGuid(), material.Id));

        AssertFailure(result, "materijal.pristup_odbijen", "Samo nastavno osoblje izvođenja može objaviti materijal.");
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_RejectsStaffOfAnotherOfferingAndSavesNothing()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var otherOfferingStaff = new InMemoryOfferingStaffChecker([(TeacherId, Guid.NewGuid())]);
        var handler = CreateHandler(repository.Object, otherOfferingStaff);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_RejectsMissingUserWithoutAskingStaffChecker()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var checker = new Mock<IOfferingStaffChecker>();
        var handler = CreateHandler(repository.Object, checker.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.Empty, material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        checker.Verify(x => x.IsStaffOnOfferingAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never);
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_ChecksAccessBeforeRevealingPublicationState()
    {
        var material = Draft();
        material.Publish();
        var repository = RepositoryWith(material);
        var handler = CreateHandler(repository.Object, StaffOnOffering());

        // Korisnik van osoblja dobija odbijanje pristupa, ne podatak da materijal nije nacrt.
        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.NewGuid(), material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
    }

    [Test]
    public async Task HandleAsync_AsksStaffCheckerForRequestingUserAndMaterialOffering()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var checker = new Mock<IOfferingStaffChecker>();
        checker.Setup(x => x.IsStaffOnOfferingAsync(TeacherId, OfferingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var handler = CreateHandler(repository.Object, checker.Object);

        await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        checker.Verify(x => x.IsStaffOnOfferingAsync(
            TeacherId, OfferingId, It.IsAny<CancellationToken>()), Times.Once);
    }

    // --- Objava odbijena ako neki prilog nema sačuvanu datoteku (tačka 2) ---

    private const string MissingFilesCode = "materijal.nedostaju_datoteke";

    private static MaterialAttachment AttachmentOf(Material material, string fileName, string storageKey) =>
        new(Guid.NewGuid(), material.Id, fileName, "application/pdf", 10, storageKey);

    private async Task<MaterialAttachment> UploadAsync(
        IAttachmentFileStorage storage,
        InMemoryMaterialAttachmentRepository attachments,
        Material material,
        string fileName)
    {
        var key = await storage.SaveAsync(Content("sadrzaj " + fileName));
        var attachment = AttachmentOf(material, fileName, key.Value);
        await attachments.AddAsync(attachment);
        return attachment;
    }

    [Test]
    public async Task HandleAsync_AllAttachmentsHaveStoredFiles_MaterialIsPublished()
    {
        var materials = new InMemoryMaterialRepository();
        var material = Draft();
        await materials.AddAsync(material);
        var attachments = new InMemoryMaterialAttachmentRepository();
        var storage = new LocalDiskAttachmentFileStorage(_root);
        await UploadAsync(storage, attachments, material, "skripta.pdf");
        await UploadAsync(storage, attachments, material, "primeri.zip");
        var handler = CreateHandler(materials, StaffOnOffering(), attachments, storage);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        var saved = (await materials.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(saved.PublicationState, Is.EqualTo(MaterialPublicationState.Published));
        });
    }

    [Test]
    public async Task HandleAsync_MaterialWithoutAttachments_IsPublishedWithoutTouchingStorage()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(repository.Object, StaffOnOffering(), fileStorage: storage.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.IsSuccess, Is.True);
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_FileDeletedFromStorage_PublishRejectedAndMaterialStaysDraft()
    {
        var materials = new InMemoryMaterialRepository();
        var material = Draft();
        await materials.AddAsync(material);
        var attachments = new InMemoryMaterialAttachmentRepository();
        var storage = new LocalDiskAttachmentFileStorage(_root);
        await UploadAsync(storage, attachments, material, "skripta.pdf");
        var lost = await UploadAsync(storage, attachments, material, "primeri.zip");
        await storage.DeleteAsync(lost.StorageKey);
        var handler = CreateHandler(materials, StaffOnOffering(), attachments, storage);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        var saved = (await materials.GetByIdAsync(material.Id)).Value;
        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo(MissingFilesCode));
            Assert.That(result.Error.Message, Does.Contain("primeri.zip"));
            Assert.That(result.Error.Message, Does.Not.Contain("skripta.pdf"));
            Assert.That(saved.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        });
    }

    [Test]
    public async Task HandleAsync_SeveralFilesMissing_ListsAllMissingNamesAndSavesNothing()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var attachments = new InMemoryMaterialAttachmentRepository();
        await attachments.AddAsync(AttachmentOf(material, "skripta.pdf", "kljuc-1"));
        await attachments.AddAsync(AttachmentOf(material, "primeri.zip", "kljuc-2"));
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Stream>.Failure(
                "prilog.sadrzaj_nedostaje", "Sadržaj priloga ne postoji u skladištu.", Stream.Null));
        var handler = CreateHandler(repository.Object, StaffOnOffering(), attachments, storage.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo(MissingFilesCode));
            Assert.That(result.Error.Message, Does.Contain("skripta.pdf").And.Contain("primeri.zip"));
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        });
        VerifyNothingSaved(repository);
    }

    // Samo prilog.sadrzaj_nedostaje znači datoteku koja nedostaje; ostale greške skladišta se prosleđuju.
    [TestCase("prilog.citanje_neuspesno", "Sadržaj priloga nije pročitan.")]
    [TestCase("zahtev.otkazan", "Zahtev je otkazan.")]
    public async Task HandleAsync_StorageError_IsPassedOnAndNothingIsSaved(string code, string message)
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var attachments = new InMemoryMaterialAttachmentRepository();
        await attachments.AddAsync(AttachmentOf(material, "skripta.pdf", "kljuc-1"));
        var storage = new Mock<IAttachmentFileStorage>();
        storage
            .Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Stream>.Failure(code, message, Stream.Null));
        var handler = CreateHandler(repository.Object, StaffOnOffering(), attachments, storage.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(result.Error.Code, Is.EqualTo(code));
            Assert.That(result.Error.Message, Is.EqualTo(message));
            Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        });
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_ChecksStorageKeyOfEveryAttachmentAndClosesOpenedContent()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var attachments = new InMemoryMaterialAttachmentRepository();
        await attachments.AddAsync(AttachmentOf(material, "skripta.pdf", "kljuc-1"));
        await attachments.AddAsync(AttachmentOf(material, "primeri.zip", "kljuc-2"));
        var opened = new List<TrackingStream>();
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        storage
            .Setup(s => s.OpenReadAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                var stream = new TrackingStream();
                opened.Add(stream);
                return MaterialResult<Stream>.Success(stream);
            });
        var handler = CreateHandler(repository.Object, StaffOnOffering(), attachments, storage.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.IsSuccess, Is.True);
        storage.Verify(s => s.OpenReadAsync("kljuc-1", It.IsAny<CancellationToken>()), Times.Once);
        storage.Verify(s => s.OpenReadAsync("kljuc-2", It.IsAny<CancellationToken>()), Times.Once);
        storage.VerifyNoOtherCalls();
        Assert.That(opened.All(s => s.IsDisposed), Is.True, "Otvoren sadržaj priloga mora biti zatvoren.");
    }

    [Test]
    public async Task HandleAsync_MissingFileOfAnotherMaterial_DoesNotBlockPublish()
    {
        var materials = new InMemoryMaterialRepository();
        var material = Draft();
        var other = Draft();
        await materials.AddAsync(material);
        await materials.AddAsync(other);
        var attachments = new InMemoryMaterialAttachmentRepository();
        await attachments.AddAsync(AttachmentOf(other, "tudji.pdf", Guid.NewGuid().ToString("N")));
        var handler = CreateHandler(
            materials, StaffOnOffering(), attachments, new LocalDiskAttachmentFileStorage(_root));

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.IsSuccess, Is.True);
    }

    [Test]
    public async Task HandleAsync_UserNotOnStaff_IsRejectedBeforeCheckingAttachments()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var attachments = new Mock<IMaterialAttachmentRepository>(MockBehavior.Strict);
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(repository.Object, StaffOnOffering(), attachments.Object, storage.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(Guid.NewGuid(), material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.pristup_odbijen"));
        attachments.VerifyNoOtherCalls();
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_AlreadyPublished_DoesNotCheckAttachments()
    {
        var material = Draft();
        material.Publish();
        var repository = RepositoryWith(material);
        var attachments = new Mock<IMaterialAttachmentRepository>(MockBehavior.Strict);
        var storage = new Mock<IAttachmentFileStorage>(MockBehavior.Strict);
        var handler = CreateHandler(repository.Object, StaffOnOffering(), attachments.Object, storage.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.That(result.Error.Code, Is.EqualTo("materijal.nije_nacrt"));
        attachments.VerifyNoOtherCalls();
        storage.VerifyNoOtherCalls();
    }

    [Test]
    public async Task HandleAsync_AfterMissingFileIsUploadedAgain_MaterialCanBePublished()
    {
        var materials = new InMemoryMaterialRepository();
        var material = Draft();
        await materials.AddAsync(material);
        var attachments = new InMemoryMaterialAttachmentRepository();
        var storage = new LocalDiskAttachmentFileStorage(_root);
        var lost = await UploadAsync(storage, attachments, material, "skripta.pdf");
        await storage.DeleteAsync(lost.StorageKey);
        var handler = CreateHandler(materials, StaffOnOffering(), attachments, storage);

        var rejected = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));
        await attachments.RemoveAsync(lost.Id);
        await UploadAsync(storage, attachments, material, "skripta.pdf");
        var accepted = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        Assert.Multiple(() =>
        {
            Assert.That(rejected.Error.Code, Is.EqualTo(MissingFilesCode));
            Assert.That(accepted.IsSuccess, Is.True);
        });
    }

    // --- Granično: greška repozitorijuma se prosleđuje ---

    [Test]
    public async Task HandleAsync_SaveFails_ReturnsRepositoryError()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        repository
            .Setup(x => x.UpdateAsync(It.IsAny<Material>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Unit>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Unit()));
        var handler = CreateHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, material.Id));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
    }

    [Test]
    public async Task HandleAsync_CancelledRequest_ReturnsCancelledNotAccessDenied()
    {
        var material = Draft();
        var repository = RepositoryWith(material);
        var handler = CreateHandler(repository.Object, StaffOnOffering());

        var result = await handler.HandleAsync(
            new PublishMaterialCommand(TeacherId, material.Id),
            new CancellationToken(canceled: true));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        Assert.That(material.PublicationState, Is.EqualTo(MaterialPublicationState.Draft));
        VerifyNothingSaved(repository);
    }

    [Test]
    public async Task HandleAsync_RepositoryReadFails_ReturnsRepositoryErrorNotNotFound()
    {
        var repository = new Mock<IMaterialRepository>();
        repository
            .Setup(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(MaterialResult<Material>.Failure("zahtev.otkazan", "Zahtev je otkazan.", new Material()));
        var checker = new Mock<IOfferingStaffChecker>(MockBehavior.Strict);
        var handler = CreateHandler(repository.Object, checker.Object);

        var result = await handler.HandleAsync(new PublishMaterialCommand(TeacherId, Guid.NewGuid()));

        AssertFailure(result, "zahtev.otkazan", "Zahtev je otkazan.");
        VerifyNothingSaved(repository);
    }

    private sealed class TrackingStream : MemoryStream
    {
        public bool IsDisposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
